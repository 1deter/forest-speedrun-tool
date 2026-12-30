using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What changes in the world during a timed run, for the replay (T-1210;
    // Data/WorldSet). Read-only prefixes: each looks at the thing before the
    // game takes or cuts it and changes nothing. Nothing is read between two
    // changes, so a run pays only for what it does.
    //
    // PICKUPS (IL, game-notes *Placed pickups across a load*, the header of
    // Game/PickupKeeper): a taken pickup goes through PickUp.ClearOut(bool),
    // which hides it, hands it to its pool or destroys it. It also runs for
    // one that stays: an endless pile, and a full bag's "fake drop" that
    // leaves the thing itself lying there. So the prefix only notes it, and
    // it counts as taken once it is seen gone, within the next frames
    // (Destroy lands at the frame's end). Some are handed to a pool by
    // PickUp.TryPool alone, before ClearOut is asked, and clothing has an
    // ending of its own, ClothingPickup.DoDestroy: the same note there.
    // One that is hidden, not destroyed, may be cleared out again and again by the
    // game's own look at what the player owns (PickUp.OwnershipCheck): `Used` is
    // set since the first time, and it is no change (T-2803).
    // Dropped sticks and stones the game clears away by itself, a minute old and
    // far from the runner, go by destroyAfter.destroyMe: noted the same way.
    // Not seen: a kind that goes inside its own Update (Game/PartTable has
    // the types Mushroom, Berry and Mud). The chanterelles and twin berries
    // of the forest are PickUps and are seen here (in game, 2026-12-22).
    //
    // BUSHES (IL, game-notes *Trees, bushes and saplings*): the same four
    // methods Game/NatureKeeper (the practice file) keeps a copy at. The two
    // do not know each other.
    //
    // TREES (IL, game-notes *Trees, bushes and saplings*): the first hit swaps
    // in the chopped model (DoSpawnCutTree); each one after it on a
    // chunk (TreeCutChunk.Hit) may change its damage; DoFallTree and
    // DoFallTreeExplosion return the falling trunk, whose way is physics:
    // it is followed among the run's props (Data/PropTrack) until the game
    // swaps it for its logs. A tree is named by its CoopTreeId.
    //
    // Bushes are named by the scene object's path, as names
    // repeat; its place tells two of one name apart.
    // ------------------------------------------------------------------
    public static class WorldWatch
    {
        public struct Change
        {
            public string Kind, Name, State;
            public Vector3 P;
            public float At;          // Time.unscaledTime
        }

        private struct Leaving
        {
            public GameObject Target;
            public Change C;
            public int Frame;
        }

        /// IL; Game/WorldStage too.
        public const string ClothingType = "TheForest.Player.Clothing.ClothingPickup";

        /// Set while a timed run records. Off, every prefix returns at once.
        public static bool Recording;

        /// Set around the savestates' own chopping (Game/NatureKeeper), which is no hit of the runner's.
        public static bool Muted;

        /// Seen since the module last took them (main thread).
        public static readonly List<Change> Pending = new List<Change>();

        public static string Status = "not installed";

        /// The trunks falling now: object, tree id.
        private static readonly List<GameObject> Trunks = new List<GameObject>();
        private static readonly List<int> TrunkKeys = new List<int>();
        private static readonly List<string> TrunkNames = new List<string>();

        private const int MaxPending = 256;
        private const int MaxTold = 4096;     // a great fire can end in one frame, and an end left out would burn on
        private const int SettleFrames = 3;   // a taken thing is gone by then, or it stays
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly List<Leaving> LeavingNow = new List<Leaving>();
        private static readonly HashSet<int> CutSeen = new HashSet<int>();
        private static readonly HashSet<int> Felled = new HashSet<int>();   // the last hit's own note comes after the fall's
        private static readonly Dictionary<Type, FieldInfo> LodFields = new Dictionary<Type, FieldInfo>();

        private static string _missing = "";
        private static Harmony _harmony;
        private static PropertyInfo _used;
        private static FieldInfo _itemId, _destroyTarget, _lodTree, _treeId, _damage;
        private static Type _treeHealth, _treeIdType, _chunk, _pickUp;
        private static readonly Dictionary<Type, FieldInfo> TargetFields = new Dictionary<Type, FieldInfo>();
        private static readonly int[] Damage = new int[TreeLook.Chunks], Whole = new int[TreeLook.Chunks];

        public static void Install(ManualLogSource log, string harmonyId)
        {
            int hooks = 0;
            _missing = "";
            try
            {
                Type pickUp = GameBridge.FindGameType("TheForest.Items.World.PickUp");
                MethodInfo clearOut = pickUp != null ? pickUp.GetMethod("ClearOut", Inst, null, new[] { typeof(bool) }, null) : null;
                if (pickUp != null)
                {
                    _itemId = pickUp.GetField("_itemId", Inst);
                    _destroyTarget = pickUp.GetField("_destroyTarget", Inst);
                    _used = pickUp.GetProperty("Used", Inst);
                    if (_used == null) _missing += " PickUp.Used";
                }
                _harmony = new Harmony(harmonyId + ".worldwatch");
                hooks += Patch("PickUp.ClearOut", _itemId != null ? clearOut : null, "ClearOutPrefix", null);
                Type bush = GameBridge.FindGameType("BushDamage"), cutBush = GameBridge.FindGameType("CutBush2");
                hooks += Patch("BushDamage.CutDownReal", Plain(bush, "CutDownReal"), "CutPrefix", null);
                hooks += Patch("BushDamage.DespawnBush", Plain(bush, "DespawnBush"), "CutPrefix", null);
                hooks += Patch("CutBush2.CutDown", Plain(cutBush, "CutDown"), "CutPrefix", null);
                hooks += Patch("CutBush2.DespawnBush", Plain(cutBush, "DespawnBush"), "CutPrefix", null);
                hooks += Patch("PickUp.TryPool", _itemId != null ? Named(pickUp, "TryPool") : null, "ClearOutPrefix", null);
                hooks += Patch("ClothingPickup.DoDestroy", Plain(GameBridge.FindGameType(ClothingType), "DoDestroy"), "ClothingPrefix", null);
                _pickUp = _itemId != null ? pickUp : null;
                hooks += Patch("destroyAfter.destroyMe", _pickUp != null ? Plain(GameBridge.FindGameType("destroyAfter"), "destroyMe") : null, "TimerPrefix", null);
                _treeHealth = GameBridge.FindGameType("TreeHealth");
                _treeIdType = GameBridge.FindGameType("CoopTreeId");
                _chunk = GameBridge.FindGameType("TreeCutChunk");
                _lodTree = _treeHealth != null ? _treeHealth.GetField("LodTree", Inst) : null;
                _treeId = _treeIdType != null ? _treeIdType.GetField("Id", Inst) : null;
                _damage = _chunk != null ? _chunk.GetField("damage", Inst) : null;
                bool trees = _lodTree != null && _treeId != null && _damage != null;
                hooks += Patch("TreeCutChunk.Hit", trees ? Named(_chunk, "Hit") : null, null, "ChunkPostfix");
                hooks += Patch("TreeHealth.DoSpawnCutTree", trees ? Plain(_treeHealth, "DoSpawnCutTree") : null, null, "FirstHitPostfix");
                hooks += Patch("TreeHealth.DoFallTree", trees ? Plain(_treeHealth, "DoFallTree") : null, null, "FallPostfix");
                hooks += Patch("TreeHealth.DoFallTreeExplosion", trees ? Plain(_treeHealth, "DoFallTreeExplosion") : null, null, "FallPostfix");
                Status = "watching (" + hooks + "/12)" + (_missing.Length > 0 ? ", not found:" + _missing : "");
            }
            catch (Exception e) { Status = "error after " + hooks + " of 12: " + e.Message; }
            if (log != null) log.LogInfo("Replay world: " + Status + ".");
        }

        private static MethodInfo Plain(Type t, string name)
        {
            return t != null ? t.GetMethod(name, Inst, null, Type.EmptyTypes, null) : null;
        }

        /// The type's one method of this name, whatever it takes; null for none or several.
        private static MethodInfo Named(Type t, string name)
        {
            MethodInfo found = null;
            MethodInfo[] all = t.GetMethods(Inst | BindingFlags.DeclaredOnly);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].Name != name) continue;
                if (found != null) return null;
                found = all[i];
            }
            return found;
        }

        private static int Patch(string what, MethodInfo m, string prefix, string postfix)
        {
            if (m == null) { _missing += " " + what; return 0; }
            _harmony.Patch(m, Mine(prefix), Mine(postfix));
            return 1;
        }

        private static HarmonyMethod Mine(string name)
        {
            return name != null ? new HarmonyMethod(typeof(WorldWatch).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)) : null;
        }

        public static void Uninstall()
        {
            Recording = false;
            Reset();
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
        }

        /// A new run: nothing carries over.
        public static void Reset()
        {
            Pending.Clear();
            LeavingNow.Clear();
            CutSeen.Clear();
            Felled.Clear();
            Trunks.Clear();
            TrunkKeys.Clear();
            TrunkNames.Clear();
        }

        /// While a spot is armed, and as its run starts: only what happened in the last `seconds`
        /// stays. The pickup that starts the clock is taken before the clock runs (T-1369).
        public static void KeepRecent(float seconds)
        {
            float from = Time.unscaledTime - seconds;
            for (int i = Pending.Count - 1; i >= 0; i--) if (Pending[i].At < from) Pending.RemoveAt(i);
            for (int i = LeavingNow.Count - 1; i >= 0; i--) if (LeavingNow[i].C.At < from) LeavingNow.RemoveAt(i);
            // Older ones may have been put back by a restore since, and are news again.
            if (Pending.Count == 0) { CutSeen.Clear(); Felled.Clear(); }
            Trunks.Clear();
            TrunkKeys.Clear();
            TrunkNames.Clear();
        }

        /// RunRecorder.PropSource: where the falling trunks are.
        public static void Read(RunRecorder run, float t, bool full)
        {
            for (int i = Trunks.Count - 1; i >= 0; i--)
            {
                PropSet props = run.Props();
                if (props == null) return;
                GameObject g = Trunks[i];
                bool gone = g == null || !g.activeInHierarchy;
                if (gone) props.Leave(t, TrunkKeys[i], PropTrack.Gone);
                else if (full)
                {
                    Quaternion q = g.transform.rotation;
                    props.Read(t, TrunkKeys[i], TrunkNames[i], g.transform.position, new Turn(q.x, q.y, q.z, q.w));
                }
                if (!gone) continue;
                Trunks.RemoveAt(i);
                TrunkKeys.RemoveAt(i);
                TrunkNames.RemoveAt(i);
            }
        }

        /// Each frame of a recorded run: the pickups that did go are changes now.
        public static void Tick()
        {
            for (int i = LeavingNow.Count - 1; i >= 0; i--)
            {
                Leaving l = LeavingNow[i];
                bool gone = l.Target == null || !l.Target.activeInHierarchy;
                if (gone) Pending.Add(l.C);
                if (gone || Time.frameCount - l.Frame >= SettleFrames) LeavingNow.RemoveAt(i);
            }
        }

        // Read-only; none of these throws into the game.
        private static void ClearOutPrefix(object __instance)
        {
            if (!Recording || LeavingNow.Count >= MaxPending) return;
            try { if (!GoneBefore(__instance)) Note(__instance, _destroyTarget, ((int)_itemId.GetValue(__instance)).ToString(CultureInfo.InvariantCulture)); }
            catch (Exception) { }
        }

        // Hidden by an earlier ClearOut (T-2803).
        private static bool GoneBefore(object pickup)
        {
            GameObject target = _destroyTarget != null ? _destroyTarget.GetValue(pickup) as GameObject : null;
            return target != null && !target.activeInHierarchy && _used != null && (bool)_used.GetValue(pickup, null);
        }

        // The game's own timer looks at a dropped stick or stone: with the runner some way off it goes (T-2606).
        // Tick sees whether it did. Before Game/PickupKeeper's own prefix there: that hides it, and an object that is off is not found here.
        [HarmonyPriority(Priority.First)]
        private static void TimerPrefix(MonoBehaviour __instance)
        {
            if (!Recording || LeavingNow.Count >= MaxPending) return;
            try
            {
                Component pickup = __instance.GetComponentInChildren(_pickUp, false);
                if (pickup != null) ClearOutPrefix(pickup);
            }
            catch (Exception) { }
        }

        private static void ClothingPrefix(object __instance)
        {
            if (!Recording || LeavingNow.Count >= MaxPending) return;
            try
            {
                Component c = __instance as Component;
                if (c == null) return;
                FieldInfo f;
                Type t = c.GetType();
                if (!TargetFields.TryGetValue(t, out f)) TargetFields[t] = f = t.GetField("_destroyTarget", Inst);
                Note(__instance, f, WorldMark.Clothing);
            }
            catch (Exception) { }
        }

        private static void Note(object instance, FieldInfo targetField, string name)
        {
                Component pickup = instance as Component;
                if (pickup == null) return;
                GameObject target = targetField != null ? targetField.GetValue(instance) as GameObject : null;
                if (target == null) target = pickup.gameObject;
                for (int i = 0; i < LeavingNow.Count; i++) if (ReferenceEquals(LeavingNow[i].Target, target)) return;
                Leaving l;
                l.Target = target;
                l.Frame = Time.frameCount;
                l.C.Kind = WorldMark.Pickup;
                l.C.Name = name;
                l.C.State = WorldMark.GoneAs(target.name, target.transform.parent != null);
                l.C.P = target.transform.position;
                l.C.At = Time.unscaledTime;
                LeavingNow.Add(l);
        }

        /// A change another watcher saw (Game/BurnWatch).
        internal static void Tell(string kind, string name, string state, Vector3 p, float at)
        {
            if (Pending.Count >= MaxTold) return;
            Change c;
            c.Kind = kind;
            c.Name = name;
            c.State = state;
            c.P = p;
            c.At = at;
            Pending.Add(c);
        }

        /// What a bush or a tree is called in a run, by its scene object.
        internal static string SceneName(Component lod, out bool tree)
        {
            Component id = _treeIdType != null && _treeId != null ? lod.GetComponent(_treeIdType) : null;
            tree = id != null;
            return tree ? ((int)_treeId.GetValue(id)).ToString(CultureInfo.InvariantCulture) : TransformPath.Of(lod.transform);
        }

        /// The scene object of the tree a script of its view sits on; null for none.
        internal static Component TreeLod(Component of)
        {
            Component health = _treeHealth != null && _lodTree != null ? of.GetComponentInParent(_treeHealth) : null;
            return health != null ? _lodTree.GetValue(health) as Component : null;
        }

        // A tree's id and place from its view's TreeHealth; false for one without (a sapling, a greeble).
        private static bool TreeOf(Component health, out int id, out Vector3 p)
        {
            id = 0;
            p = Vector3.zero;
            Component lod = health != null ? _lodTree.GetValue(health) as Component : null;
            Component idc = lod != null ? lod.GetComponent(_treeIdType) : null;
            if (idc == null) return false;
            id = (int)_treeId.GetValue(idc);
            p = lod.transform.position;
            return true;
        }

        // The standing tree became the chopped model, every chunk still whole.
        private static void FirstHitPostfix(object __instance)
        {
            if (!Recording || Muted || Pending.Count >= MaxPending) return;
            try
            {
                int id;
                Vector3 p;
                if (TreeOf(__instance as Component, out id, out p)) Tree(id, p, TreeLook.Write(Whole));
            }
            catch (Exception) { }
        }

        private static void ChunkPostfix(object __instance)
        {
            if (!Recording || Pending.Count >= MaxPending) return;
            try
            {
                Component chunk = __instance as Component;
                Component health = chunk != null ? chunk.GetComponentInParent(_treeHealth) : null;
                int id;
                Vector3 p;
                if (!TreeOf(health, out id, out p) || Felled.Contains(id)) return;
                Transform root = health.transform;
                for (int i = 0; i < Damage.Length; i++) Damage[i] = 4;   // a chunk that is not there is out
                for (int c = 0; c < root.childCount; c++)
                {
                    Transform child = root.GetChild(c);
                    int slot;
                    if (!int.TryParse(child.name, NumberStyles.Integer, CultureInfo.InvariantCulture, out slot) || slot < 1 || slot > TreeLook.Chunks) continue;
                    Component k = child.GetComponentInChildren(_chunk);
                    if (k != null) Damage[slot - 1] = (int)(float)_damage.GetValue(k);
                }
                Tree(id, p, TreeLook.Write(Damage));
            }
            catch (Exception) { }
        }

        private static void FallPostfix(object __instance, GameObject __result)
        {
            if (!Recording || Pending.Count >= MaxPending) return;
            try
            {
                int id;
                Vector3 p;
                if (!TreeOf(__instance as Component, out id, out p)) return;
                Felled.Add(id);
                Tree(id, p, TreeLook.Fallen);
                if (__result == null) return;
                // The part the physics moves: the trunk itself, or one below it.
                Rigidbody moves = __result.GetComponentInChildren<Rigidbody>(true);
                Trunks.Add(moves != null ? moves.gameObject : __result);
                TrunkKeys.Add(__result.GetInstanceID());
                TrunkNames.Add(TreeLook.TrunkKind + id.ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception) { }
        }

        private static void Tree(int id, Vector3 p, string state)
        {
            Tell(WorldMark.Tree, id.ToString(CultureInfo.InvariantCulture), state, p, Time.unscaledTime);
        }

        private static void CutPrefix(object __instance)
        {
            if (!Recording || Pending.Count >= MaxPending) return;
            try
            {
                Component view = __instance as Component;
                if (view == null) return;
                FieldInfo f;
                Type t = view.GetType();
                if (!LodFields.TryGetValue(t, out f)) LodFields[t] = f = t.GetField("LodBase", Inst);
                Component lod = f != null ? f.GetValue(__instance) as Component : null;
                string name;
                Vector3 p;
                if (lod == null)
                {
                    // One that burns has let go of its scene object. Cut twice in one go, it is told twice: the same end.
                    if (BurnWatch.SceneOf(view, out name, out p)) Tell(WorldMark.Bush, name, WorldMark.Gone, p, Time.unscaledTime);
                    return;
                }
                if (!CutSeen.Add(lod.GetInstanceID())) return;
                Tell(WorldMark.Bush, TransformPath.Of(lod.transform), WorldMark.Gone, lod.transform.position, Time.unscaledTime);
            }
            catch (Exception) { }
        }
    }
}
