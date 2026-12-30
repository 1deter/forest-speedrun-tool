using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What a run changed in the world, on stage in its replay (T-1210;
    // Data/WorldSet, Data/WorldPlay): taken pickups go, cut bushes go,
    // chopped trees show their notches, fall and leave the stump.
    //
    // A PICTURE ONLY. The game's own cut or pickup would count in the
    // stats, fill the bag, wake enemies and change the save, so none is
    // ever called. The live thing stays whole and only its renderers are
    // off; a tree's look is a copy of the game's chopped model with no
    // script or collider on it. So the replay may jump anywhere on the bar,
    // and whatever ends it, putting the renderers back is all there is.
    //
    // THE PICTURE AT IT (a flower's leaf, a berry's mouth; SheenBillboard) is switched on by the
    // game in every frame, by the distance (IL), so its renderer off does not last: it loses its
    // mesh, as Game/SceneStage does it at buildings (T-2261).
    //
    // THE GAME'S OWN SWITCHING: a tree or bush is a scene object whose view
    // (LOD_Base.CurrentLodTransform) changes with the distance. The hidden
    // ones are looked at again a few at a time: a new view is hidden, the
    // old one's renderers are on again before the pool hands it on.
    //
    // A placed pickup (a mushroom) is such a scene object too, and its far
    // view is a bare model with no PickUp on it. Seen from
    // far off, or with FarViews off, what the runner took at
    // their feet can stand there as the far view (T-1223). So the scene
    // object is what is looked for first; its near view, `High`, names the
    // item. Not where a view holds more than the pickup (berries on a bush):
    // there the pickup alone goes, and only in the near view.
    //
    // Any other pickup is found by its item id near the recorded place. One
    // that is not there (its cave is not loaded, or it came into the world
    // during the run: a log, a dropped stick) is looked for again while the
    // camera is near, and so is one the pool has since put somewhere else.
    // ------------------------------------------------------------------
    internal sealed class WorldStage
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const float PickupReach = 0.6f, BushReach = 0.5f;   // metres from the recorded place
        private const float Moved = 1.5f;        // further from its place than this it is the pool's again
        private const float Near = 80f;          // looked for again this near the camera
        private const int MostNamed = 8;         // of what is not found, in the log
        private const int ChecksAFrame = 40;     // hidden things looked at again

        /// One recorded thing and what stands for it in the scene.
        private sealed class Actor
        {
            public Component Live;                // the pickup, or the LOD object of a bush, a tree, a placed pickup
            public Vector3 At;                    // where a lone pickup was found
            public Transform View;                // what of it is hidden now
            public readonly List<Renderer> Off = new List<Renderer>();
            public readonly List<MeshFilter> Pictures = new List<MeshFilter>();   // at it, on or off now
            public readonly List<Mesh> Were = new List<Mesh>();                   // the mesh taken off each; null = it had none yet
            public bool Hide;
            public TreeModel Model;
            public bool ModelTried;
        }

        /// A placed pickup's scene object and where its item stands.
        private struct Placed
        {
            public Component Lod;
            public string Name;
            public Vector3 P;
        }

        /// The game's chopped model as a picture.
        private sealed class TreeModel
        {
            public GameObject Root;
            public readonly GameObject[][] Fakes = new GameObject[TreeLook.Chunks][];
            public readonly GameObject[] Slots = new GameObject[TreeLook.Chunks];
            public GameObject Stump;
            public readonly List<GameObject> Rest = new List<GameObject>();   // all that goes with the fall
            public GameObject Trunk;
        }

        private readonly ManualLogSource _log;
        private readonly List<int> _changed = new List<int>();
        private readonly List<int> _missing = new List<int>();
        private readonly List<int> _hidden = new List<int>();
        private readonly HashSet<int> _claimed = new HashSet<int>();
        private readonly Dictionary<string, List<Component>> _pickups = new Dictionary<string, List<Component>>();
        private Dictionary<string, List<Transform>> _nature;
        private readonly SpotGrid _taken = new SpotGrid();
        private readonly List<Placed> _placed = new List<Placed>();
        private int _placedAt;                    // the scene events when _placed was read
        private string _mixed = "";               // a view near a taken one that holds more than it, for the log
        private string _standing = "";            // the placed ones near something not found, for the log
        private Dictionary<int, Component> _allTrees;   // for SceneObject
        private int _allTreesAt;
        private readonly Dictionary<int, Component> _trees = new Dictionary<int, Component>();
        private readonly List<PropTrack> _trunks = new List<PropTrack>();
        private readonly List<int> _trunkOf = new List<int>();
        private readonly int[] _damage = new int[TreeLook.Chunks];
        private readonly List<Renderer> _read = new List<Renderer>();
        private WorldPlay _play;
        private Actor[] _actors;
        private int _checkAt, _missAt;
        private bool _saidModel;

        private static bool _bound;
        private static Type _pickUp, _clothing, _lodBase, _treeIdType, _treeHealth, _chunk, _stump, _bushDamage, _cutBush, _board;
        private static FieldInfo _itemId, _view, _high, _treeId, _trunk, _upper, _keepSize;
        private static readonly FieldInfo[] FakeFields = new FieldInfo[4];

        public WorldStage(ManualLogSource log) { _log = log; }

        private static void Bind()
        {
            if (_bound) return;
            _bound = true;
            _pickUp = GameBridge.FindGameType("TheForest.Items.World.PickUp");
            _clothing = GameBridge.FindGameType(WorldWatch.ClothingType);
            _lodBase = GameBridge.FindGameType("LOD_Base");
            _treeIdType = GameBridge.FindGameType("CoopTreeId");
            _treeHealth = GameBridge.FindGameType("TreeHealth");
            _chunk = GameBridge.FindGameType("TreeCutChunk");
            _stump = GameBridge.FindGameType("ExplodeTreeStump");
            _bushDamage = GameBridge.FindGameType("BushDamage");
            _cutBush = GameBridge.FindGameType("CutBush2");
            _board = GameBridge.FindGameType("SheenBillboard");
            if (_pickUp != null) _itemId = _pickUp.GetField("_itemId", Any);
            if (_lodBase != null)
            {
                _view = _lodBase.GetField("CurrentLodTransform", Any);
                _high = _lodBase.GetField("High", Any);
            }
            if (_treeIdType != null) _treeId = _treeIdType.GetField("Id", Any);
            if (_treeHealth != null)
            {
                _trunk = _treeHealth.GetField("Trunk", Any);
                _upper = _treeHealth.GetField("TrunkUpperSpawn", Any);
                _keepSize = _treeHealth.GetField("dontScaleTrunk", Any);
            }
            for (int i = 0; i < FakeFields.Length && _chunk != null; i++) FakeFields[i] = _chunk.GetField("Fake" + (i + 1), Any);
        }

        // --- the start and the end ---------------------------------------------------

        public void Set(WorldSet set, PropSet props)
        {
            Clear();
            Bind();
            set = set != null ? set.Only(false) : null;   // its fires are Game/BurnStage's
            if (set == null || set.Empty) return;
            FarCells.AfterDraw = KeepDark;
            _play = new WorldPlay(set);
            _actors = new Actor[_play.Things.Count];
            int pickups = 0, bushes = 0, trees = 0;
            for (int i = 0; i < _actors.Length; i++)
            {
                _actors[i] = new Actor();
                string kind = _play.Things[i].Kind;
                if (kind == WorldMark.Pickup) pickups++;
                else if (kind == WorldMark.Bush) bushes++;
                else if (kind == WorldMark.Tree) trees++;
            }
            if (pickups > 0)
            {
                for (int i = 0; i < _actors.Length; i++) if (_play.Things[i].Kind == WorldMark.Pickup) _taken.Add(_play.Things[i].P);
                ReadPlaced();
                ReadPickups();
            }
            if (bushes > 0) ReadNature();
            if (trees > 0) ReadTrees();
            int found = 0, placed = 0;
            for (int i = 0; i < _actors.Length; i++)
            {
                if (Find(i, false))
                {
                    found++;
                    if (_play.Things[i].Kind == WorldMark.Pickup && IsLod(_actors[i].Live)) placed++;
                }
                else
                {
                    _missing.Add(i);
                    if (_play.Things[i].Kind == WorldMark.Pickup) NameStanding(_play.Things[i]);
                }
            }
            for (int i = 0; props != null && i < props.Props.Count; i++)
            {
                if (!props.Props[i].Kind.StartsWith(TreeLook.TrunkKind, StringComparison.Ordinal)) continue;
                int at = TreeAt(props.Props[i].Kind.Substring(TreeLook.TrunkKind.Length));
                if (at < 0) continue;
                _trunks.Add(props.Props[i]);
                _trunkOf.Add(at);
            }
            string missing = "";
            for (int i = 0; i < _missing.Count && i < MostNamed; i++)
            {
                WorldThing m = _play.Things[_missing[i]];
                missing += (i == 0 ? " Not here yet: " : ", ") + m.Kind + " " + m.Name + " at " + m.P.ToString("0.0");
            }
            if (_missing.Count > MostNamed) missing += " and " + (_missing.Count - MostNamed) + " more";
            if (_mixed.Length > 0) missing += " Views that hold more than the pickup are left whole from afar, such as " + _mixed + ".";
            if (_standing.Length > 0) missing += " Another item's scene object stands there:" + _standing + ".";
            _log.LogInfo("Replay world: the run changed " + pickups + " pickup(s), " + bushes + " bush(es), " + trees + " tree(s); " + found +
                         " found here now (" + placed + " pickup(s) by their scene object), " + _trunks.Count + " trunk(s) fall." + missing);
        }

        private int TreeAt(string id)
        {
            for (int i = 0; i < _play.Things.Count; i++)
                if (_play.Things[i].Kind == WorldMark.Tree && _play.Things[i].Name == id) return i;
            return -1;
        }

        /// Everything drawn again, every copy gone.
        public void Clear()
        {
            FarCells.AfterDraw = null;
            for (int i = 0; _actors != null && i < _actors.Length; i++)
            {
                Reveal(_actors[i]);
                TreeModel m = _actors[i].Model;
                if (m == null) continue;
                if (m.Root != null) UnityEngine.Object.Destroy(m.Root);
                if (m.Trunk != null) UnityEngine.Object.Destroy(m.Trunk);
            }
            _actors = null;
            _play = null;
            _changed.Clear();
            _missing.Clear();
            _hidden.Clear();
            _claimed.Clear();
            _pickups.Clear();
            _nature = null;
            _allTrees = null;
            _taken.Clear();
            _placed.Clear();
            _mixed = _standing = "";
            _trees.Clear();
            _trunks.Clear();
            _trunkOf.Clear();
            _checkAt = _missAt = 0;
        }

        // --- which object it is ---------------------------------------------------------

        private void ReadPickups()
        {
            AddPickups(_pickUp);
            AddPickups(_clothing);
        }

        private void AddPickups(Type t)
        {
            if (t == null) return;
            UnityEngine.Object[] all = WakeNotes.All(t);
            for (int i = 0; i < all.Length; i++)
            {
                Component c = all[i] as Component;
                string name = PickupName(c);
                if (name == null) continue;
                List<Component> l;
                if (!_pickups.TryGetValue(name, out l)) _pickups[name] = l = new List<Component>();
                l.Add(c);
            }
        }

        // The scene objects near what was taken whose near view is one pickup and nothing else.
        // At the start, and again after a scene came or went while something is still missing.
        private void ReadPlaced()
        {
            _placed.Clear();
            _placedAt = SceneCache.SceneEvents;
            if (_lodBase == null || _high == null || _view == null || _taken.Empty) return;
            UnityEngine.Object[] all = WakeNotes.All(_lodBase);
            for (int i = 0; i < all.Length; i++)
            {
                Component lod = all[i] as Component;
                if (lod == null) continue;
                Transform at = lod.transform;
                if (!_taken.Near(at.position)) continue;
                GameObject high = Object(_high.GetValue(lod));
                bool more = false;
                Component item = high != null ? LonePickup(high, out more) : null;
                if (more && _mixed.Length == 0) _mixed = high.name;
                if (item == null) continue;
                Placed p;
                p.Lod = lod;
                p.Name = PickupName(item);
                // A view stands at its scene object's place and turn, at the prefab's own size.
                p.P = at.position + at.rotation * (Quaternion.Inverse(high.transform.rotation) * (Place(item) - high.transform.position));
                if (p.Name != null) _placed.Add(p);
            }
        }

        // A view's one pickup, when taking it takes all there is to see; else null (`more`: it has one, and other things).
        private static Component LonePickup(GameObject view, out bool more)
        {
            more = false;
            Component item = _pickUp != null ? view.GetComponentInChildren(_pickUp, true) : null;
            if (item == null && _clothing != null) item = view.GetComponentInChildren(_clothing, true);
            if (item == null) return null;
            Transform goes = Target(item).transform;
            Renderer[] drawn = view.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < drawn.Length && !more; i++) more = !drawn[i].transform.IsChildOf(goes);
            return more ? null : item;
        }

        private static bool IsLod(Component c) { return _lodBase != null && _lodBase.IsInstanceOfType(c); }

        // Not taken for it: a stick dropped beside a mushroom is no mushroom. Said, in case a kind names its item otherwise.
        private void NameStanding(WorldThing t)
        {
            for (int i = 0; i < _placed.Count && _standing.Length < 200; i++)
                if (_placed[i].Name != t.Name && (_placed[i].P - t.P).sqrMagnitude <= PickupReach * PickupReach)
                    _standing += " " + _placed[i].Name + " for " + t.Name;
        }

        private Component PlacedAt(WorldThing t)
        {
            Component best = null;
            float at = PickupReach * PickupReach;
            for (int i = 0; i < _placed.Count; i++)
            {
                Placed p = _placed[i];
                if (p.Lod == null || p.Name != t.Name || _claimed.Contains(p.Lod.GetInstanceID())) continue;
                float d = (p.P - t.P).sqrMagnitude;
                if (d > at) continue;
                at = d;
                best = p.Lod;
            }
            return best;
        }

        private static string PickupName(Component c)
        {
            if (c == null) return null;
            if (_pickUp != null && _pickUp.IsInstanceOfType(c)) return _itemId != null ? ((int)_itemId.GetValue(c)).ToString(CultureInfo.InvariantCulture) : null;
            return _clothing != null && _clothing.IsInstanceOfType(c) ? WorldMark.Clothing : null;
        }

        private void ReadNature()
        {
            _nature = new Dictionary<string, List<Transform>>();
            GameObject root = GameObject.Find("Nature_Spawned");
            Transform r = root != null ? root.transform : null;
            for (int i = 0; r != null && i < r.childCount; i++)
            {
                Transform c = r.GetChild(i);
                List<Transform> l;
                string name = c.name;
                if (!_nature.TryGetValue(name, out l)) _nature[name] = l = new List<Transform>(1);
                l.Add(c);
            }
        }

        private void ReadTrees()
        {
            if (_treeIdType == null || _treeId == null || _lodBase == null) return;
            HashSet<int> wanted = new HashSet<int>();
            for (int i = 0; i < _play.Things.Count; i++)
            {
                int id;
                if (_play.Things[i].Kind == WorldMark.Tree && int.TryParse(_play.Things[i].Name, NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) wanted.Add(id);
            }
            UnityEngine.Object[] all = SceneCache.Trees(_treeIdType);
            for (int i = 0; i < all.Length; i++)
            {
                Component c = all[i] as Component;
                if (c == null) continue;
                int id = (int)_treeId.GetValue(c);
                if (wanted.Contains(id)) _trees[id] = c.GetComponent(_lodBase);
            }
        }

        private bool Find(int i, bool around)
        {
            WorldThing t = _play.Things[i];
            Component found = null;
            if (t.Kind == WorldMark.Tree)
            {
                int id;
                if (int.TryParse(t.Name, NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) _trees.TryGetValue(id, out found);
            }
            else if (t.Kind == WorldMark.Pickup)
            {
                List<Component> l;
                found = PlacedAt(t);
                if (found == null && _pickups.TryGetValue(t.Name, out l)) found = Nearest(l, t);
                if (found == null && around) found = PickupAround(t);
            }
            else if (t.Kind == WorldMark.Bush)
            {
                found = BushAt(t, true);
                if (found == null && around) found = BushAround(t, true);
            }
            if (found == null) return false;
            _claimed.Add(found.GetInstanceID());
            _actors[i].Live = found;
            if (t.Kind == WorldMark.Pickup && !IsLod(found)) _actors[i].At = Place(found);
            return true;
        }

        // Never another berry of the same bush: the one taken may be gone in the watcher's world (T-2262).
        private Component Nearest(List<Component> l, WorldThing t)
        {
            Component best = null;
            float at = PickupReach * PickupReach;
            bool named = WorldMark.NamesPart(t.First);
            for (int i = 0; i < l.Count; i++)
            {
                Component c = l[i];
                if (c == null || !c.gameObject.activeInHierarchy || !Target(c).activeInHierarchy || _claimed.Contains(c.GetInstanceID())) continue;
                float d = (Place(c) - t.P).sqrMagnitude;
                if (d > at) continue;
                Transform part = named ? Target(c).transform : null;
                if (named && WorldMark.OtherPart(t.First, WorldMark.GoneAs(part.name, part.parent != null))) continue;
                at = d;
                best = c;
            }
            return best;
        }

        // Recorded is the place of what the game destroys, which can be a parent of the pickup.
        private static Vector3 Place(Component c)
        {
            GameObject t = Target(c);
            return t != null ? t.transform.position : c.transform.position;
        }

        private static readonly Dictionary<Type, FieldInfo> TargetFields = new Dictionary<Type, FieldInfo>();

        private static GameObject Target(Component c)
        {
            FieldInfo f;
            Type t = c.GetType();
            if (!TargetFields.TryGetValue(t, out f)) TargetFields[t] = f = t.GetField("_destroyTarget", Any);
            GameObject g = f != null ? f.GetValue(c) as GameObject : null;
            return g != null ? g : c.gameObject;
        }

        private readonly Collider[] _hits = new Collider[64];
        private readonly List<Component> _around = new List<Component>();

        private Component PickupAround(WorldThing t)
        {
            int n = Physics.OverlapSphereNonAlloc(t.P, 2.5f, _hits, ~0, QueryTriggerInteraction.Collide);
            _around.Clear();
            for (int i = 0; i < n; i++)
            {
                Component c = _pickUp != null ? _hits[i].GetComponentInParent(_pickUp) : null;
                if (c == null && _clothing != null) c = _hits[i].GetComponentInParent(_clothing);
                if (c != null && PickupName(c) == t.Name) _around.Add(c);
            }
            return Nearest(_around, t);
        }

        /// The scene object of a recorded bush or tree (Game/BurnStage); null when it is not here.
        public Component SceneObject(string name, Vector3 p)
        {
            Bind();
            int id;
            if (int.TryParse(name, NumberStyles.Integer, CultureInfo.InvariantCulture, out id))
            {
                Component tree;
                if (_allTrees == null || _allTreesAt != SceneCache.SceneEvents) ReadAllTrees();
                return _allTrees.TryGetValue(id, out tree) && tree != null ? tree.GetComponent(_lodBase) : null;
            }
            if (_lodBase == null) return null;
            if (_nature == null) ReadNature();
            WorldThing t = new WorldThing();
            t.Kind = WorldMark.Bush;
            t.Name = name;
            t.P = p;
            return BushAt(t, false) ?? BushAround(t, false);
        }

        // Every tree's id once, for the few that burn; again after a scene came or went.
        private void ReadAllTrees()
        {
            _allTrees = new Dictionary<int, Component>();
            _allTreesAt = SceneCache.SceneEvents;
            UnityEngine.Object[] all = _treeIdType != null && _treeId != null && _lodBase != null ? SceneCache.Trees(_treeIdType) : null;
            Func<object, int> id = all != null ? FastField.Instance<int>(_treeId) : null;
            for (int i = 0; all != null && i < all.Length; i++) if (all[i] != null) _allTrees[id(all[i])] = all[i] as Component;
        }

        /// The prefab of a scene object's near view.
        internal static GameObject NearView(Component lod) { return _high != null ? Object(_high.GetValue(lod)) : null; }

        // `free`: not one another recorded thing stands for already.
        private Component BushAt(WorldThing t, bool free)
        {
            List<Transform> l;
            if (_nature == null || !t.Name.StartsWith("Nature_Spawned/", StringComparison.Ordinal)) return null;
            if (!_nature.TryGetValue(t.Name.Substring("Nature_Spawned/".Length), out l)) return null;
            for (int i = 0; i < l.Count; i++)
            {
                if (l[i] == null || (l[i].position - t.P).sqrMagnitude > BushReach * BushReach) continue;
                Component lod = l[i].GetComponent(_lodBase);
                if (lod != null && !(free && _claimed.Contains(lod.GetInstanceID()))) return lod;
            }
            return null;
        }

        private Component BushAround(WorldThing t, bool free)
        {
            int n = Physics.OverlapSphereNonAlloc(t.P, 2.5f, _hits, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                Component c = _bushDamage != null ? _hits[i].GetComponentInParent(_bushDamage) : null;
                if (c == null && _cutBush != null) c = _hits[i].GetComponentInParent(_cutBush);
                Component lod = c != null ? ActorReplica.Member(c, "LodBase") as Component : null;
                if (lod != null && !(free && _claimed.Contains(lod.GetInstanceID())) && (lod.transform.position - t.P).sqrMagnitude <= BushReach * BushReach) return lod;
            }
            return null;
        }

        // --- every frame -------------------------------------------------------------------

        public void Show(float t, Vector3 eye)
        {
            if (_play == null) return;
            _play.Go(t, _changed);
            for (int i = 0; i < _changed.Count; i++) Apply(_changed[i]);
            LookAgain();
            LookFor(eye);
            for (int i = 0; i < _trunks.Count; i++) ShowTrunk(_trunks[i], _actors[_trunkOf[i]], t);
        }

        private void Apply(int i)
        {
            Actor a = _actors[i];
            a.Hide = _play.Things[i].Now >= 0;
            if (ReferenceEquals(a.Live, null)) return;
            if (Left(a)) { LetGo(i); return; }
            if (_play.Things[i].Kind == WorldMark.Tree) ShowTree(i);
            if (a.Hide)
            {
                Hide(a);
                if (!_hidden.Contains(i)) _hidden.Add(i);
            }
            else
            {
                Reveal(a);
                _hidden.Remove(i);
            }
        }

        /// What of a thing is drawn now: a pickup itself, a bush's or tree's view.
        private Transform ViewOf(Actor a)
        {
            if (a.Live == null) return null;
            if (!IsLod(a.Live)) return Target(a.Live).activeInHierarchy ? Target(a.Live).transform : null;
            return ViewOf(a.Live);
        }

        /// The view of a scene object the game shows now; null for none.
        internal static Transform ViewOf(Component lod)
        {
            Transform v = lod != null && _view != null ? _view.GetValue(lod) as Transform : null;
            return v != null && v.gameObject.activeInHierarchy ? v : null;
        }

        private static readonly Type _gridded = PartTable.FindType("CullingGridRenderer");

        private void Hide(Actor a)
        {
            Transform v = ViewOf(a);
            if (v == a.View) { NoPictures(a); return; }
            Reveal(a);
            if (v == null) return;
            // The pool may have handed on the view of another hidden thing not looked at
            // since: that one lets go first, or it would draw this one again later.
            for (int i = 0; i < _hidden.Count; i++) if (_actors[_hidden[i]].View == v) Reveal(_actors[_hidden[i]]);
            a.View = v;
            v.GetComponentsInChildren<Renderer>(false, _read);
            for (int i = 0; i < _read.Count; i++)
            {
                // One the game's grid keeps dark for its distance: it would light it again as the camera comes near (Game/FarCells).
                bool grid = !_read[i].enabled && _gridded != null && _read[i].GetComponent(_gridded) != null;
                if (!_read[i].enabled && !grid) continue;
                _read[i].enabled = false;
                a.Off.Add(_read[i]);
            }
            _read.Clear();
            if (_board == null) return;
            Component[] boards = v.GetComponentsInChildren(_board, true);
            for (int i = 0; i < boards.Length; i++)
            {
                MeshFilter f = boards[i].GetComponent<MeshFilter>();
                if (f == null) continue;
                a.Pictures.Add(f);
                a.Were.Add(null);
            }
            NoPictures(a);
        }

        // Again at each look: one that was never on gets its mesh as it first comes on.
        private static void NoPictures(Actor a)
        {
            for (int i = 0; i < a.Pictures.Count; i++)
            {
                Mesh m = a.Pictures[i] != null ? a.Pictures[i].sharedMesh : null;
                if (m == null) continue;
                a.Were[i] = m;
                a.Pictures[i].sharedMesh = null;
            }
        }

        private static void Reveal(Actor a)
        {
            for (int i = 0; i < a.Off.Count; i++) if (a.Off[i] != null) Light(a.Off[i]);
            a.Off.Clear();
            for (int i = 0; i < a.Pictures.Count; i++) if (a.Pictures[i] != null && a.Were[i] != null && a.Pictures[i].sharedMesh == null) a.Pictures[i].sharedMesh = a.Were[i];
            a.Pictures.Clear();
            a.Were.Clear();
            a.View = null;
        }

        // One of the game's grid is lit or dark as its cell is now: it takes that as it comes in anew
        // (CullingGridRenderer.OnDisable lights it, OnEnable gives it the cell's state).
        private static void Light(Renderer r)
        {
            r.enabled = true;
            Behaviour grid = _gridded != null ? r.GetComponent(_gridded) as Behaviour : null;
            if (grid == null || !grid.isActiveAndEnabled) return;
            grid.enabled = false;
            grid.enabled = true;
        }

        // The grid goes with the camera and lights whatever is in its reach, what the run felled too.
        private void KeepDark()
        {
            for (int i = 0; i < _hidden.Count; i++)
            {
                List<Renderer> off = _actors[_hidden[i]].Off;
                for (int k = 0; k < off.Count; k++) if (off[k] != null && off[k].enabled) off[k].enabled = false;
            }
        }

        private void LookAgain()
        {
            for (int n = Mathf.Min(ChecksAFrame, _hidden.Count); n > 0; n--)
            {
                if (_checkAt >= _hidden.Count) _checkAt = 0;
                int i = _hidden[_checkAt++];
                if (Left(_actors[i])) { LetGo(i); return; }
                Hide(_actors[i]);
            }
        }

        // A lone pickup the pool took back, or put somewhere else, is another one's now.
        private static bool Left(Actor a)
        {
            if (a.Live == null) return true;
            return !IsLod(a.Live) && (!Target(a.Live).activeInHierarchy || (Place(a.Live) - a.At).sqrMagnitude > Moved * Moved);
        }

        private void LetGo(int i)
        {
            Actor a = _actors[i];
            Reveal(a);
            if (!ReferenceEquals(a.Live, null)) _claimed.Remove(a.Live.GetInstanceID());
            a.Live = null;
            _hidden.Remove(i);
            _missing.Add(i);
        }

        // One thing not found yet per frame, when it is near and gone at this time.
        private void LookFor(Vector3 eye)
        {
            if (_missing.Count > 0 && !_taken.Empty && _placedAt != SceneCache.SceneEvents) ReadPlaced();
            for (int n = Mathf.Min(ChecksAFrame, _missing.Count); n > 0; n--)
            {
                if (_missAt >= _missing.Count) _missAt = 0;
                int i = _missing[_missAt];
                if (!_actors[i].Hide || _play.Things[i].Kind == WorldMark.Tree || (_play.Things[i].P - eye).sqrMagnitude > Near * Near) { _missAt++; continue; }
                if (Find(i, true)) { _missing.RemoveAt(_missAt); Apply(i); }
                else _missAt++;
                return;
            }
        }

        // --- trees -------------------------------------------------------------------------

        private void ShowTree(int i)
        {
            Actor a = _actors[i];
            string state = _play.StateOf(i);
            if (state == null)
            {
                if (a.Model != null && a.Model.Root != null) a.Model.Root.SetActive(false);
                return;
            }
            if (!a.ModelTried)
            {
                a.ModelTried = true;
                string why;
                a.Model = BuildTree(a.Live, out why);
                if (a.Model == null && !_saidModel)
                {
                    _saidModel = true;
                    _log.LogWarning("Replay world: a chopped tree is shown as gone, " + why + ".");
                }
            }
            TreeModel m = a.Model;
            if (m == null || m.Root == null) return;
            bool stands = TreeLook.TryRead(state, _damage);
            m.Root.SetActive(true);
            for (int k = 0; k < m.Rest.Count; k++) m.Rest[k].SetActive(stands);
            for (int s = 0; s < TreeLook.Chunks && stands; s++)
            {
                if (m.Slots[s] == null) continue;
                int picture = TreeLook.Picture(_damage[s]);
                m.Slots[s].SetActive(picture > 0);
                for (int k = 0; k < m.Fakes[s].Length; k++) if (m.Fakes[s][k] != null) m.Fakes[s][k].SetActive(k + 1 == picture);
            }
        }

        // The chopped model is the `Trunk` prefab of the tree's near view; the falling
        // piece that model's `TrunkUpperSpawn` (IL). Made under an inactive holder, so
        // nothing on them wakes before it is gone.
        private static TreeModel BuildTree(Component lod, out string why)
        {
            why = "the game's names for it were not found";
            if (_high == null || _treeHealth == null || _trunk == null || _chunk == null) return null;
            GameObject high = Object(_high.GetValue(lod));
            Component health = high != null ? high.GetComponentInChildren(_treeHealth, true) : null;
            GameObject prefab = health != null ? Object(_trunk.GetValue(health)) : null;
            if (prefab == null) { why = "its near view names no chopped model"; return null; }
            Transform at = lod.transform;
            TreeModel m = new TreeModel();
            m.Root = new GameObject("ForestOverlay_Tree");
            m.Root.SetActive(false);
            m.Root.transform.position = at.position;
            m.Root.transform.rotation = at.rotation;
            GameObject whole = UnityEngine.Object.Instantiate(prefab, m.Root.transform) as GameObject;
            Component cut = whole != null ? whole.GetComponentInChildren(_treeHealth, true) : null;
            if (cut == null) { why = "the chopped model did not copy"; UnityEngine.Object.Destroy(m.Root); return null; }
            whole.transform.localPosition = Vector3.zero;
            whole.transform.localRotation = Quaternion.identity;
            // As the game does: the near view's own size, not the scene object's.
            if (!(_keepSize != null && (bool)_keepSize.GetValue(health))) whole.transform.localScale = high.transform.localScale;
            GameObject upper = _upper != null ? Object(_upper.GetValue(cut)) : null;

            Transform body = cut.transform;
            Component stump = _stump != null ? whole.GetComponentInChildren(_stump, true) : null;
            for (int c = 0; c < body.childCount; c++)
            {
                Transform child = body.GetChild(c);
                if (stump != null && (stump.transform == child || stump.transform.IsChildOf(child))) { m.Stump = child.gameObject; continue; }
                m.Rest.Add(child.gameObject);
                int slot;
                if (!int.TryParse(child.name, NumberStyles.Integer, CultureInfo.InvariantCulture, out slot) || slot < 1 || slot > TreeLook.Chunks) continue;
                Component chunk = child.GetComponentInChildren(_chunk, true);
                if (chunk == null) continue;
                m.Slots[slot - 1] = child.gameObject;
                m.Fakes[slot - 1] = new GameObject[FakeFields.Length];
                for (int k = 0; k < FakeFields.Length; k++)
                    m.Fakes[slot - 1][k] = FakeFields[k] != null ? Object(FakeFields[k].GetValue(chunk)) : null;
            }
            ArmsReplica.Strip(whole);
            if (ArmsReplica.Remaining(whole) > 0) { why = "a script of the chopped model could not be removed"; UnityEngine.Object.Destroy(m.Root); return null; }
            whole.SetActive(true);

            if (upper == null) return m;
            m.Trunk = new GameObject("ForestOverlay_Trunk");
            m.Trunk.SetActive(false);
            GameObject falls = UnityEngine.Object.Instantiate(upper, m.Trunk.transform) as GameObject;
            if (falls != null)
            {
                falls.transform.localPosition = Vector3.zero;
                falls.transform.localRotation = Quaternion.identity;
                falls.transform.localScale = whole.transform.localScale;
                // What was recorded is the part the physics moves, which may lie below the top.
                Rigidbody moves = falls.GetComponentInChildren<Rigidbody>(true);
                if (moves != null && moves.transform != falls.transform)
                {
                    Quaternion back = Quaternion.Inverse(moves.transform.rotation);
                    Vector3 off = moves.transform.position - m.Trunk.transform.position;
                    falls.transform.localRotation = back;
                    falls.transform.localPosition = -(back * off);
                }
                ArmsReplica.Strip(falls);
            }
            if (falls == null || ArmsReplica.Remaining(falls) > 0)
            {
                UnityEngine.Object.Destroy(m.Trunk);
                m.Trunk = null;
                return m;
            }
            falls.SetActive(true);
            return m;
        }

        internal static GameObject Object(object o)
        {
            GameObject g = o as GameObject;
            Component c = o as Component;
            return g != null ? g : c != null ? c.gameObject : null;
        }

        private static void ShowTrunk(PropTrack o, Actor a, float t)
        {
            GameObject g = a.Model != null ? a.Model.Trunk : null;
            if (g == null) return;
            Vector3 p;
            Turn q;
            bool on = o.ShownAt(t) && o.Path.At(t, out p, out q);
            if (!on) { if (g.activeSelf) g.SetActive(false); return; }
            o.Path.At(t, out p, out q);
            g.transform.position = p;
            g.transform.rotation = new Quaternion(q.X, q.Y, q.Z, q.W);
            if (!g.activeSelf) g.SetActive(true);
        }
    }
}
