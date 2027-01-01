using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Keeps taken world pickups so an in-place savestate restore can put
    // them back.
    //
    // WHY (IL, TheForest.Items.World.PickUp.ClearOut(fakeDrop)): unless it
    // is a fake drop or a multiplayer destroy, a taken pickup is
    //   _disableInsteadOfDestroy -> Used = true, GrabExit, target.SetActive(false)
    //   otherwise               -> unparent, TryPool() or Destroy(_destroyTarget)
    //                              (never for _infinite pickups)
    // Most world pickups (the keycard: C6_Props/.../Keycard) carry no
    // UniqueIdentifier, so the level serializer never records them and
    // only a fresh scene load brings them back - which is why a menu load
    // respawns them and LoadNow cannot.
    //
    // WHAT: while armed, a prefix sets _disableInsteadOfDestroy on such a
    // pickup before the game's own ClearOut runs, so the game takes its
    // own "disable" branch instead of destroying it, and remembers it.
    // Restore() re-enables the ones the savestate had. Pickups that DO
    // carry an identifier are left to the serializer. One that has the flag
    // already is hidden by the game itself: it is remembered too, else
    // Restore() knows nothing of it. A pool's object may have it from an earlier taking,
    // OnSpawned doesn't reset it (T-2634).
    //
    // The game clears away by itself, taken by nobody, a pickup the player owns already
    // (PickUp.OwnershipCheck, each time its cell is asked; IL). Destroyed, it is asked once;
    // kept hidden, again and again (live; the caller not traced): it is noted once (T-2803).
    // By the script, not the object: one with two PickUps has both to be put back.
    //
    // Armed only once savestates are in use this session (practice), so
    // normal play never keeps hidden objects around.
    // ------------------------------------------------------------------
    public sealed class PickupKeeper
    {
        private sealed class Taken
        {
            public Component Pickup;
            public GameObject Target;
            public string Key;
            public int At;              // Now() when it was hidden, by a taking or by a restore
            public bool Spare;          // never taken: a stick a restore had too many of (SettleSticks)
            public bool OwnFlag;        // the game's own "hide it" flag was on already (T-2634)
            public bool ByTimer;        // the game cleared it away, nobody took it (T-2606)
            public bool Away;           // a loose copy a restore's capture did not have: only one that has it brings it back (T-0450)
            public bool AtCapture;      // the capture being restored has this very one (MirrorRoots)
        }

        // A pickup a restore put back, and when it was gone: a capture made
        // while it was gone has it in the inventory, so going back to that
        // capture takes it out of the world again.
        private sealed class PutBackPickup
        {
            public Component Pickup;
            public GameObject Target;
            public string Key;
            public Vector3 Position;
            public TakenSpans Gone;
            public Transform Pool;          // of a pool's own object: its place counts also once the object is gone
            public string Name;
        }
        private static readonly Dictionary<int, PutBackPickup> PutBacks = new Dictionary<int, PutBackPickup>();

        // The mark of the capture being restored (its `spawned` line, this
        // world only): MirrorRoots reads it before the load, ResumeTimers
        // ends it for the pickups and hands it to PanelKeeper.
        private static int _captureMark = -1;

        /// The capture an in-place restore is putting back, in Now()'s
        /// numbers; -1 when its file is of another world or has no mark.
        public static int RestoredMark { get; private set; }

        /// The same before the pickups step, which ends it.
        public static int RestoringMark { get { return _captureMark; } }

        public static bool Armed;

        private static readonly List<Taken> TakenList = new List<Taken>();

        private static ManualLogSource _log;
        private static Type _uniqueIdType;
        private static Type _coopAnimalType;
        private static FieldInfo _itemId;
        private static FieldInfo _destroyTarget;
        private static FieldInfo _disable;
        private static FieldInfo _infinite;
        private static PropertyInfo _used;
        private static MethodInfo _clearOut;

        // The phantom stick (fix list 2, author, once after Quick loads): a
        // stick picked up, gone, nothing in the inventory. A PickUp.Collect
        // that clears the pickup while the item's count does not rise logs
        // one line (the plane axe a Quick load re-created did exactly that
        // at its max of 1). Explained in T-0053: at the max the game fake-
        // drops it (game-notes *A pickup taken with the inventory full*);
        // those are kept for a restore now, and not counted as gone.
        private static FieldInfo _localInventory;
        private static MethodInfo _amountOf;
        private static MethodInfo _maxAmountOf;
        private static bool _inCollect;
        private static bool _clearedInCollect;
        private static int _collectItem;
        private static int _countBefore;

        /// Item id -> name for log lines (set by the owner; may be null).
        public static Func<int, string> NameOf;

        // T-0418: the game's despawn timer on a dropped copy (destroyAfter:
        // game-notes *A dropped copy's despawn timer*). Unity cannot read the
        // time left, so the start of each root copy's timer is recorded here
        // (Time.time, by the component's instance id).
        private struct TimerStart
        {
            public MonoBehaviour Comp;
            public float At;
        }
        private static readonly Dictionary<int, TimerStart> TimerStarts = new Dictionary<int, TimerStart>();
        private static readonly List<int> DeadTimerKeys = new List<int>();
        private static int _timerPruneAt = 256;
        private static Type _destroyAfterType;
        private static FieldInfo _destroyTime, _destroyDistance, _useUnscaled;
        internal const string DestroyMe = "destroyMe";

        // T-2606: the timers of loose pickups that hang under something (a cut
        // sapling's sticks). What lies at the scene's root MirrorRoots makes again;
        // these are kept hidden when their timer would destroy them.
        private static readonly List<MonoBehaviour> HungTimers = new List<MonoBehaviour>();
        private static Type _pickUpType;
        // T-2609: the capture being restored, its sticks under cut saplings: those that are nowhere
        // any more (all, for a capture from another world), all of their places, the ones there by their
        // own ids, and the cut models this restore made (SettleSticks).
        private static readonly Dictionary<int, DroppedPoses.Pose> GoneSticks = new Dictionary<int, DroppedPoses.Pose>();
        private static readonly List<Vector3> StickPlaces = new List<Vector3>();
        private static readonly HashSet<int> OwnSticks = new HashSet<int>();
        private static readonly List<GameObject> NewCuts = new List<GameObject>();
        private static bool _ownWorld;
        private static string _stateWorld = "";    // the world the capture being restored was made in
        private const float SticksNear = 10f;   // of the cut, pushed ones too
        private static int _clearedAway;        // of those the last Restore put back, by the timer

        // T-0418: copies a restore made again, by their own instance id ->
        // the captured id they stand for, so the next restore of that
        // capture keeps them (their new id is below its mark). With the world that capture was made in: a Full
        // load gives a new one, and a Quick load after it must know its copies all the same (T-0450).
        private sealed class Remade
        {
            public GameObject Copy;
            public string World;
            public int CapturedId;
        }
        private static readonly Dictionary<int, Remade> RemadeFrom = new Dictionary<int, Remade>();

        // T-0418: the recorded copies of the last MirrorRoots, for
        // ResumeTimers once the load is done.
        private static readonly List<GameObject> TimerCopies = new List<GameObject>();
        private static readonly List<DroppedPoses.Pose> TimerPoses = new List<DroppedPoses.Pose>();
        private static readonly List<bool> TimerReshown = new List<bool>();
        private static readonly HashSet<int> TimerSeen = new HashSet<int>();

        // T-0418: the item's own drop prefab (Item._pickupPrefab, a Transform).
        private static bool _prefabLookupLoaded;
        private static MethodInfo _itemById;
        private static FieldInfo _pickupPrefab;
        private static readonly Dictionary<int, Transform> Prefabs = new Dictionary<int, Transform>();

        private Harmony _harmony;

        public string Status { get; private set; }
        public int KeptCount { get { return TakenList.Count; } }

        public PickupKeeper(ManualLogSource log)
        {
            _log = log;
            Status = "not installed";
        }

        public void Install(string harmonyId)
        {
            Type pickUp = GameBridge.FindGameType("TheForest.Items.World.PickUp");
            _uniqueIdType = GameBridge.FindGameType("UniqueIdentifier");
            _coopAnimalType = GameBridge.FindGameType("CoopAnimal");
            if (pickUp == null || _uniqueIdType == null) { Status = "PickUp type not found"; _log.LogWarning("PickupKeeper: " + Status); return; }

            _pickUpType = pickUp;
            BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            _itemId = pickUp.GetField("_itemId", inst);
            _destroyTarget = pickUp.GetField("_destroyTarget", inst);
            _disable = pickUp.GetField("_disableInsteadOfDestroy", inst);
            _infinite = pickUp.GetField("_infinite", inst);
            _used = pickUp.GetProperty("Used", inst);

            MethodInfo clearOut = pickUp.GetMethod("ClearOut", inst, null, new[] { typeof(bool) }, null);
            _clearOut = clearOut;
            if (clearOut == null || _destroyTarget == null || _disable == null)
            {
                Status = "PickUp.ClearOut / fields not found";
                _log.LogWarning("PickupKeeper: " + Status);
                return;
            }

            try
            {
                _harmony = new Harmony(harmonyId + ".pickups");
                _harmony.Patch(clearOut, new HarmonyMethod(typeof(PickupKeeper).GetMethod("ClearOutPrefix",
                    BindingFlags.Static | BindingFlags.NonPublic)),
                    new HarmonyMethod(typeof(PickupKeeper).GetMethod("ClearOutPostfix",
                    BindingFlags.Static | BindingFlags.NonPublic)));
                Status = "hooked";

                MethodInfo collect = pickUp.GetMethod("Collect", inst, null, Type.EmptyTypes, null);
                Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                Type inv = GameBridge.FindGameType("TheForest.Items.Inventory.PlayerInventory");
                if (local != null) _localInventory = local.GetField("Inventory", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (inv != null)
                {
                    _amountOf = inv.GetMethod("AmountOf", inst, null, new[] { typeof(int), typeof(bool) }, null);
                    _maxAmountOf = inv.GetMethod("GetMaxAmountOf", inst, null, new[] { typeof(int) }, null);
                }
                if (collect != null && _localInventory != null && _amountOf != null && _itemId != null)
                {
                    _harmony.Patch(collect,
                        new HarmonyMethod(typeof(PickupKeeper).GetMethod("CollectPrefix", BindingFlags.Static | BindingFlags.NonPublic)),
                        new HarmonyMethod(typeof(PickupKeeper).GetMethod("CollectPostfix", BindingFlags.Static | BindingFlags.NonPublic)));
                    Status += ", collect watched";
                }

                // T-0418: when each dropped copy's despawn timer started -
                // from plugin start, so a copy dropped before the first
                // capture has an age too.
                _destroyAfterType = GameBridge.FindGameType("destroyAfter");
                MethodInfo daStart = _destroyAfterType != null ? _destroyAfterType.GetMethod("Start", inst, null, Type.EmptyTypes, null) : null;
                if (_destroyAfterType != null)
                {
                    _destroyTime = _destroyAfterType.GetField("destroyTime", inst);
                    _destroyDistance = _destroyAfterType.GetField("destroyDistance", inst);
                    _useUnscaled = _destroyAfterType.GetField("useUnscaledTime", inst);
                }
                if (daStart != null && _destroyTime != null && _destroyDistance != null && _useUnscaled != null)
                {
                    _harmony.Patch(daStart, null,
                        new HarmonyMethod(typeof(PickupKeeper).GetMethod("DestroyAfterStartPostfix", BindingFlags.Static | BindingFlags.NonPublic)));
                    Status += ", despawn timers watched";
                    MethodInfo goes = _destroyAfterType.GetMethod(DestroyMe, inst, null, Type.EmptyTypes, null);
                    if (goes != null) _harmony.Patch(goes, new HarmonyMethod(typeof(PickupKeeper).GetMethod("DestroyMePrefix", BindingFlags.Static | BindingFlags.NonPublic)));
                    else _log.LogWarning("PickupKeeper: destroyAfter.destroyMe not found; a cut sapling's sticks the game clears away stay gone.");
                }
                else _log.LogWarning("PickupKeeper: destroyAfter.Start / its fields not found; a restore leaves dropped copies' despawn timers as they are.");
            }
            catch (Exception ex)
            {
                Status = "Harmony: " + ex.Message;
            }
            _log.LogInfo("PickupKeeper: " + Status + ".");
        }

        public void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            TakenList.Clear();
            PutBacks.Clear();
            TwinPickups.Forget();
            TimerStarts.Clear();
            HungTimers.Clear();
            RemadeFrom.Clear();
            ForgetSticks();
            TimerCopies.Clear();
            TimerPoses.Clear();
            TimerReshown.Clear();
            TimerSeen.Clear();
        }

        // A fake drop (Collect with the inventory full, T-0053): the game
        // spawns a dynamic copy (Stick_Dynamic) and, when DoFakeDrop says
        // false, clears the pickup like a taken one - so it is kept too. When
        // DoFakeDrop says true the pickup itself is the dropped item and stays
        // active: the postfix undoes what the prefix did.
        private static Component _fakePickup;
        private static GameObject _fakeTarget;
        private static string _fakeKey;
        private static bool _fakeOwn;

        // Never throws into the game; never skips the original.
        private static void ClearOutPrefix(object __instance, bool fakeDrop)
        {
            if (_inCollect && !fakeDrop) _clearedInCollect = true;
            _fakePickup = null;
            if (!Armed) return;
            try
            {
                bool own = (bool)_disable.GetValue(__instance);               // the game hides this one itself
                if (_infinite != null && (bool)_infinite.GetValue(__instance)) return;

                GameObject target = _destroyTarget.GetValue(__instance) as GameObject;
                Component pickup = __instance as Component;
                if (target == null || pickup == null) return;
                if (!target.activeSelf && IsKept(pickup)) return;             // hidden and noted already (T-2803)
                if (HasIdentifier(target)) return;                            // the serializer owns it

                _disable.SetValue(__instance, true);

                if (fakeDrop)
                {
                    _fakePickup = pickup;
                    _fakeTarget = target;
                    _fakeKey = KeyFor(pickup, target);
                    _fakeOwn = own;
                    return;
                }

                Taken t = new Taken();
                t.Pickup = pickup;
                t.Target = target;
                t.Key = KeyFor(pickup, target);
                t.At = Now();
                t.OwnFlag = own;
                TakenList.Add(t);
            }
            catch (Exception) { }
        }

        private static void ClearOutPostfix(object __instance, bool fakeDrop)
        {
            if (!fakeDrop || _fakePickup == null || !ReferenceEquals(_fakePickup, __instance)) return;
            Component pickup = _fakePickup;
            GameObject target = _fakeTarget;
            string key = _fakeKey;
            _fakePickup = null;
            _fakeTarget = null;
            _fakeKey = null;
            try
            {
                if (target != null && target.activeSelf)
                {
                    _disable.SetValue(pickup, _fakeOwn);                      // DoFakeDrop kept it: not taken
                    return;
                }
                Taken t = new Taken();
                t.Pickup = pickup;
                t.Target = target;
                t.Key = key;
                t.At = Now();
                t.OwnFlag = _fakeOwn;
                TakenList.Add(t);
            }
            catch (Exception) { }
        }

        // Only while armed (savestates in use), like the keeping itself.
        private static void CollectPrefix(object __instance)
        {
            _inCollect = false;
            if (!Armed) return;
            try
            {
                _collectItem = (int)_itemId.GetValue(__instance);
                _countBefore = AmountOf(_collectItem);
                _clearedInCollect = false;
                _inCollect = true;
            }
            catch (Exception) { }
        }

        private static void CollectPostfix(object __instance)
        {
            if (!_inCollect) return;
            _inCollect = false;
            if (!_clearedInCollect) return;
            try
            {
                int after = AmountOf(_collectItem);
                if (after < 0 || after > _countBefore) return;
                int max = -1;
                object inv = _localInventory.GetValue(null);
                if (_maxAmountOf != null && inv != null) max = (int)_maxAmountOf.Invoke(inv, new object[] { _collectItem });
                if (max == 0) return;                                          // eaten / used on the spot, never carried

                Component c = __instance as Component;
                GameObject target = _destroyTarget.GetValue(__instance) as GameObject;
                if (target == null && c != null) target = c.gameObject;
                string name = NameOf != null ? NameOf(_collectItem) : null;
                _log.LogWarning("Pickup gone, inventory unchanged: " + (name ?? "item") + " (" + _collectItem + ") at " +
                                (target != null ? target.transform.position.ToString() + " '" + PathOf(target.transform) + "'" : "?") +
                                ", count " + _countBefore + " -> " + after + " (max " + max + ").");
            }
            catch (Exception) { }
        }

        private static int AmountOf(int itemId)
        {
            object inv = _localInventory.GetValue(null);
            if (inv == null) return -1;
            return (int)_amountOf.Invoke(inv, new object[] { itemId, false });
        }

        private static string PathOf(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
            return path;
        }

        /// Drops entries whose objects a load destroyed (only an in-place
        /// restore used to prune them; the census saw 196 dead after 21
        /// load restores). Returns how many.
        public int PruneDestroyed()
        {
            int n = 0;
            for (int i = TakenList.Count - 1; i >= 0; i--)
            {
                Taken t = TakenList[i];
                if (t.Target == null || t.Pickup == null) { TakenList.RemoveAt(i); n++; }
            }
            PrunePutBacks(true);
            PruneTimerStarts();   // else up to 256 of the old worlds' scripts stay
            return n;
        }

        // `all`: also a pool's gone object whose place TakeAgain can still watch.
        private static void PrunePutBacks(bool all)
        {
            List<int> dead = null;
            foreach (KeyValuePair<int, PutBackPickup> kv in PutBacks)
                if ((kv.Value.Pickup == null || kv.Value.Target == null) && (all || kv.Value.Pool == null)) (dead ?? (dead = new List<int>())).Add(kv.Key);
            if (dead != null) for (int i = 0; i < dead.Count; i++) PutBacks.Remove(dead[i]);
        }

        /// This moment as a number a capture's `spawned` mark compares with
        /// (Data/TakenSpans); -1 when it cannot be read. The probe goes with the frame, not at once: an axe's hit
        /// comes inside a physics callback, where Unity refuses DestroyImmediate, logs an error and leaves it (T-2631).
        public static int Now()
        {
            GameObject probe = new GameObject("ForestOverlay spawn mark");
            int id = probe.GetInstanceID();
            UnityEngine.Object.Destroy(probe);
            return TakenSpans.OfInstanceId(id);
        }

        // Takes again, the game's way (its own hide branch), each pickup an
        // earlier restore put back that was gone at this capture. One that
        // moved off since (a pool's object used elsewhere) is itself left alone.
        // One that is off, elsewhere or destroyed by now has its place watched instead: likely the load unloads
        // what stood and the game puts it up again only after this (T-2266: stood on live, no line in the log).
        private static int TakeAgain(HashSet<string> present, int mark)
        {
            if (mark < 0 || present == null || _clearOut == null || !Armed) return 0;
            PrunePutBacks(false);
            List<PutBackPickup> again = new List<PutBackPickup>();
            foreach (KeyValuePair<int, PutBackPickup> kv in PutBacks)
            {
                PutBackPickup b = kv.Value;
                if (!b.Gone.Covers(mark) || present.Contains(b.Key)) continue;
                if (b.Pickup == null || b.Target == null || !b.Target.activeInHierarchy ||
                    (b.Target.transform.position - b.Position).sqrMagnitude > MatchNear * MatchNear)
                {
                    // The game's new one, there at the capture, may be listed a step beside it.
                    if (PickupMatch.ListedBeside(present, b.Key)) continue;
                    TwinPickups.GoneAt(kv.Key, b.Pickup, b.Target, b.Pool, b.Name, ItemOf(b.Key), b.Position, Time.time + TwinPickups.GoneFor);
                    continue;
                }
                // Listed where it lies now: there at the capture.
                if (present.Contains(KeyFor(b.Pickup, b.Target))) continue;
                again.Add(b);
            }
            int n = 0;
            for (int i = 0; i < again.Count; i++)
            {
                try
                {
                    int before = TakenList.Count;
                    _clearOut.Invoke(again[i].Pickup, new object[] { false });   // ClearOutPrefix keeps it
                    if (TakenList.Count > before) TakenList[TakenList.Count - 1].Key = again[i].Key;
                    n++;
                }
                catch (Exception ex)
                {
                    _log.LogWarning("PickupKeeper: could not restore " + again[i].Key + ": " + (ex.InnerException ?? ex).Message);
                }
            }
            if (n > 0) _log.LogInfo("PickupKeeper: " + n + " pickup(s) taken again (an earlier restore had put them back; gone at this capture).");
            return n;
        }

        /// Puts back kept pickups: those in `present` (the capture's list),
        /// or every kept pickup when `present` is null (no list: a v0.20.0
        /// file or a slot save - a normal load would respawn them all).
        /// Returns how many came back.
        /// `capturedAt`: its place, for what its list can tell (PickupMatch.SaysGone).
        public int Restore(HashSet<string> present, Vector3 capturedAt)
        {
            _clearedAway = 0;
            TwinPickups.Begin();
            _spots = null;
            int away = 0, beside = 0, twice = 0, gone = 0;
            string first = "";
            int restored = 0, now = TakenList.Count > 0 ? Now() : -1;
            for (int i = TakenList.Count - 1; i >= 0; i--)
            {
                Taken t = TakenList[i];
                if (t.Target == null || t.Pickup == null) { TakenList.RemoveAt(i); continue; }   // scene changed
                if (t.Away && !t.AtCapture) { if (t.Target.activeSelf) TakenList.RemoveAt(i); continue; }
                // The game showed it again meanwhile, or its pool gave it out elsewhere: nothing of it is ours to put back.
                if ((t.OwnFlag && t.Target.activeSelf) || UsedElsewhere(t)) { TakenList.RemoveAt(i); continue; }
                // A capture lists by place; one that was pushed since, or lies a hair off, is known by its own id.
                // One taken since this capture may read a step beside its place (T-2634); one gone before it stays gone.
                PutBackPickup known;
                TakenSpans spans = PutBacks.TryGetValue(t.Pickup.GetInstanceID(), out known) ? known.Gone : null;
                bool since = !t.ByTimer && !t.Spare && TakenSpans.TakenSince(spans, t.At, _captureMark);
                bool exact = present == null || t.AtCapture || present.Contains(t.Key);
                if (!exact && !((t.ByTimer || since) && PickupMatch.ListedBeside(present, t.Key)))
                {
                    if (since && ++away == 1) first = t.Key + ", nearest of its kind in the capture " + PickupMatch.NearestListed(present, t.Key);
                    if (!since && StaysGone(t, present, capturedAt)) gone++;
                    continue;
                }

                try
                {
                    // The game has put up its own there meanwhile: this one would be a second (T-2263).
                    Component own = TwinPickups.Of(t.Pickup, t.Target);
                    if (own != null)
                    {
                        NoteBack(t, now);
                        HandOver(t.Pickup.GetInstanceID(), own);
                        TakenList.RemoveAt(i);
                        twice++;
                        continue;
                    }
                    ShowAgain(t, now);
                    TwinPickups.Shown(t.Pickup, t.Target);
                    restored++;
                    if (!exact && !t.ByTimer) beside++;
                }
                catch (Exception ex)
                {
                    _log.LogWarning("PickupKeeper: could not restore " + t.Key + ": " + ex.Message);
                }
                TakenList.RemoveAt(i);
            }
            // Those it takes again now have their place watched too.
            int again = TakeAgain(present, _captureMark);
            for (int i = TakenList.Count - 1; again > 0 && i >= 0; i--, again--)
                if (StaysGone(TakenList[i], present, capturedAt)) gone++;
            if (gone > 0) _log.LogInfo("PickupKeeper: " + gone + " pickup(s) the game had put up anew are away again, gone at this capture.");
            if (twice > 0) _log.LogInfo("PickupKeeper: " + twice + " taken pickup(s) stay hidden, the game's own stands at the same place.");
            if (beside > 0) _log.LogInfo("PickupKeeper: " + beside + " pickup(s) put back that read a step (0.1 m) beside their place in the capture's list.");
            if (away > 0) _log.LogInfo("PickupKeeper: " + away + " pickup(s) taken since the capture stay away, not in its list: " + first + (away > 1 ? ", ..." : "") + ".");
            return restored;
        }

        private static List<PickupMatch.Entry> _spots;     // the present list of this restore, read when first asked

        // T-2266: as a state loads, the game puts up another where one was taken before the state was made
        // (live: a mushroom, 4 of 4). That one is taken in its place, now or when it comes; true for now.
        private static bool StaysGone(Taken t, HashSet<string> present, Vector3 capturedAt)
        {
            if (t.ByTimer || t.Spare ||
                (t.Target.transform.position - capturedAt).sqrMagnitude > PickupMatch.CloneReach * PickupMatch.CloneReach) return false;
            try
            {
                if (!PickupMatch.SaysGone(present, t.Key, PathOf(t.Target.transform), capturedAt)) return false;
                // Another item on the spot: a greeble that drew anew, nothing was taken.
                if (_spots == null)
                {
                    _spots = new List<PickupMatch.Entry>();
                    PickupMatch.Entry e;
                    foreach (string key in present) if (PickupMatch.TryParse(key, out e)) _spots.Add(e);
                }
                // No wider look for a state from another world: a pool's things stand where their scene object or
                // zone's seed says, the same after every load (game-notes *Greebles*: to 1 cm), and one of its
                // kind beside it says nothing of this one (sticks, cash).
                if (PickupMatch.SpotTaken(_spots, t.Target.transform.position, SameSpot)) return false;
                // Or it is up again itself: given out at its old place, or a berry with its bush.
                Component own = t.Target.activeInHierarchy ? t.Pickup : TwinPickups.Of(t.Pickup, t.Target);
                float until = Time.time + TwinPickups.GoneFor;
                if (own != null) return TakeInstead(t.Pickup.GetInstanceID(), t.Pickup, own, until);
                TwinPickups.Gone(t.Pickup, t.Target, until);
            }
            catch (Exception ex)
            {
                _log.LogWarning("PickupKeeper: could not keep away " + t.Key + ": " + ex.Message);
            }
            return false;
        }

        /// Takes `own` the game's way (its own hide branch) in place of `gone` (instance id `id`; it may be destroyed,
        /// or `own` itself, up again), which was away before at the same place: noted as taken when that one was, and
        /// its place watched until `until` for the next. One that is still hidden is
        /// destroyed, as a taken one is in the plain game: else every load would leave one more. (That the game
        /// let go of it is taken from the second one standing there, not read.)
        internal static bool TakeInstead(int id, Component gone, Component own, float until)
        {
            try { return Swap(id, gone, own, until); }
            catch (Exception ex)
            {
                _log.LogWarning("PickupKeeper: could not take the game's new " + own.name + ": " + (ex.InnerException ?? ex).Message);
                return false;
            }
        }

        private static bool Swap(int id, Component gone, Component own, float until)
        {
            int at = -1;
            for (int i = 0; i < TakenList.Count && at < 0; i++) if (ReferenceEquals(TakenList[i].Pickup, gone)) at = i;
            // Not in the list: one an earlier restore had put back (TakeAgain).
            PutBackPickup past;
            PutBacks.TryGetValue(id, out past);
            if ((at < 0 && past == null) || _clearOut == null || !Armed) return false;
            Taken old = at >= 0 ? TakenList[at] : null;
            string key = old != null ? old.Key : past.Key;
            int before = TakenList.Count;
            _clearOut.Invoke(own, new object[] { false });                    // ClearOutPrefix notes it
            if (TakenList.Count == before || !ReferenceEquals(TakenList[TakenList.Count - 1].Pickup, own)) return false;
            Taken t = TakenList[TakenList.Count - 1];
            t.Key = key;
            bool same = ReferenceEquals(gone, own);
            if (!same) HandOver(id, own);
            if (old != null)
            {
                t.At = old.At;
                if (same) t.OwnFlag = old.OwnFlag;                            // the first taking had set the flag
                TakenList.RemoveAt(at);
                if (!same && old.Target != null && !old.Target.activeSelf) UnityEngine.Object.Destroy(old.Target);
            }
            TwinPickups.Gone(t.Pickup, t.Target, until);
            return true;
        }

        // A pool's object lies where it was hidden until the pool gives it out again.
        private static bool UsedElsewhere(Taken t)
        {
            PickupMatch.Entry e;
            return !t.AtCapture && t.Target.transform.root.name == "Pooling" && PickupMatch.TryParse(t.Key, out e) &&
                   (t.Target.transform.position - e.Position).sqrMagnitude > MatchNear * MatchNear;
        }

        private static void ShowAgain(Taken t, int now)
        {
            if (_used != null) _used.SetValue(t.Pickup, false, null);
            _disable.SetValue(t.Pickup, t.OwnFlag);
            t.Target.SetActive(true);
            if (t.ByTimer) _clearedAway++;
            NoteBack(t, now);
        }

        private static void NoteBack(Taken t, int now)
        {
            PutBackPickup b;
            int id = t.Pickup.GetInstanceID();
            if (!PutBacks.TryGetValue(id, out b)) PutBacks[id] = b = new PutBackPickup { Gone = new TakenSpans() };
            b.Pickup = t.Pickup;
            b.Target = t.Target;
            b.Key = t.Key;
            b.Position = t.Target.transform.position;
            b.Pool = TwinPickups.PoolOf(t.Target);
            b.Name = t.Target.name;
            if (t.At >= 0) b.Gone.Add(t.At, now);
        }

        private static int ItemOf(string key)
        {
            PickupMatch.Entry e;
            return PickupMatch.TryParse(key, out e) ? e.Id : -1;
        }

        /// When `from` (its instance id: a destroyed object reads 0) was gone counts for `own` from now on, which stands in its place (TwinPickups).
        internal static void HandOver(int from, Component own)
        {
            PutBackPickup b, o;
            if (!PutBacks.TryGetValue(from, out b)) return;
            PutBacks.Remove(from);
            int id = own.GetInstanceID();
            if (PutBacks.TryGetValue(id, out o)) b.Gone.Join(o.Gone);
            GameObject target = _destroyTarget.GetValue(own) as GameObject;
            PutBacks[id] = new PutBackPickup { Pickup = own, Target = target, Key = b.Key, Position = target.transform.position, Gone = b.Gone,
                                              Pool = TwinPickups.PoolOf(target), Name = target.name };
        }

        internal static int ItemOf(Component pickup)
        {
            return _itemId != null ? (int)_itemId.GetValue(pickup) : -1;
        }

        /// The pickup under `root` that is there to take and gives this item, aimed at `root` itself; null when none.
        internal static Component SameItemIn(GameObject root, int item)
        {
            if (_itemId == null) return null;
            Component[] all = root.GetComponentsInChildren(_pickUpType, false);
            for (int i = 0; i < all.Length; i++)
                if ((int)_itemId.GetValue(all[i]) == item && (_destroyTarget.GetValue(all[i]) as GameObject) == root) return all[i];
            return null;
        }

        /// Every loaded world pickup without an identifier, keyed for a
        /// capture. Walks all PickUp components once - capture only.
        public void Snapshot(List<string> keys)
        {
            keys.Clear();
            if (_destroyTarget == null) return;

            Type pickUp = GameBridge.FindGameType("TheForest.Items.World.PickUp");
            if (pickUp == null) return;

            UnityEngine.Object[] all = UnityEngine.Object.FindObjectsOfType(pickUp);
            for (int i = 0; i < all.Length; i++)
            {
                Component c = all[i] as Component;
                if (c == null) continue;
                GameObject target = null;
                try { target = _destroyTarget.GetValue(c) as GameObject; }
                catch (Exception) { }
                if (target == null) target = c.gameObject;
                if (!target.activeInHierarchy || HasIdentifier(target)) continue;
                keys.Add(KeyFor(c, target));
            }
        }

        // ---- T-1046: one search for all of a restore's removals -----------

        // Every loaded PickUp as one search found them, plus what
        // AddToSearch put in; null = none made for this restore.
        private List<UnityEngine.Object> _search;
        private HashSet<UnityEngine.Object> _searched;
        private bool _useSearch;

        /// Walks the world's pickups once; Shared's calls read that list.
        public void Search()
        {
            Type pickUp = GameBridge.FindGameType("TheForest.Items.World.PickUp");
            UnityEngine.Object[] all = pickUp != null ? UnityEngine.Object.FindObjectsOfType(pickUp) : new UnityEngine.Object[0];
            _search = new List<UnityEngine.Object>(all);
            _searched = new HashSet<UnityEngine.Object>(all);
            _asleep = null;
        }

        // Pickups that were there but switched off at SearchAll, and where
        // more can come from: the pools clones hang under (by child count)
        // and scenes not loaded then (GetHashCode is the scene's handle).
        private List<Component> _asleep;
        private Dictionary<Transform, int> _clonePools;
        private HashSet<int> _searchedScenes;

        /// Search, and also the pickups switched off now, so SeenLate can
        /// tell the ones that switch on later without another walk.
        public void SearchAll()
        {
            Type pickUp = GameBridge.FindGameType("TheForest.Items.World.PickUp");
            UnityEngine.Object[] all = pickUp != null ? Resources.FindObjectsOfTypeAll(pickUp) : new UnityEngine.Object[0];
            _search = new List<UnityEngine.Object>();
            _searched = new HashSet<UnityEngine.Object>();
            _asleep = new List<Component>();
            _clonePools = new Dictionary<Transform, int>();
            _searchedScenes = new HashSet<int>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isLoaded) _searchedScenes.Add(SceneManager.GetSceneAt(i).GetHashCode());
            for (int i = 0; i < all.Length; i++)
            {
                Component c = all[i] as Component;
                if (c == null || !c.gameObject.scene.IsValid()) continue;   // a prefab
                Take(c);
                Transform t = c.transform;
                while (t != null && !t.name.EndsWith("(Clone)", StringComparison.Ordinal)) t = t.parent;
                if (t != null && t.parent != null) _clonePools[t.parent] = t.parent.childCount;
            }
        }

        private bool Take(Component c)
        {
            if (!c.gameObject.activeInHierarchy) { _asleep.Add(c); return false; }
            if (!_searched.Add(c)) return false;
            _search.Add(c);
            return true;
        }

        /// How many pickups switched on since SearchAll (or the last call);
        /// they join the search. No walk of the world: the known sleepers,
        /// pools that grew and scenes that loaded since.
        public int SeenLate()
        {
            if (_asleep == null) return 0;
            int n = 0, kept = 0;
            for (int i = 0; i < _asleep.Count; i++)
            {
                Component c = _asleep[i];
                if (c == null) continue;
                if (!c.gameObject.activeInHierarchy) { _asleep[kept++] = c; continue; }
                if (_searched.Add(c)) { _search.Add(c); n++; }
            }
            _asleep.RemoveRange(kept, _asleep.Count - kept);

            Type pickUp = GameBridge.FindGameType("TheForest.Items.World.PickUp");
            List<Transform> grown = null;
            foreach (KeyValuePair<Transform, int> p in _clonePools)
                if (p.Key != null && p.Key.childCount > p.Value) (grown ?? (grown = new List<Transform>())).Add(p.Key);
            for (int i = 0; grown != null && i < grown.Count; i++)
            {
                // The pool adds at the end.
                for (int k = _clonePools[grown[i]]; k < grown[i].childCount; k++) n += TakeUnder(grown[i].GetChild(k).gameObject, pickUp);
                _clonePools[grown[i]] = grown[i].childCount;
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded || !_searchedScenes.Add(s.GetHashCode())) continue;
                GameObject[] roots = s.GetRootGameObjects();
                for (int k = 0; k < roots.Length; k++) n += TakeUnder(roots[k], pickUp);
            }
            return n;
        }

        private int TakeUnder(GameObject root, Type pickUp)
        {
            int n = 0;
            Component[] under = root.GetComponentsInChildren(pickUp, true);
            for (int i = 0; i < under.Length; i++) if (Take(under[i])) n++;
            return n;
        }

        public bool HasSearch { get { return _search != null; } }

        public void ForgetSearch()
        {
            _search = null;
            _searched = null;
            _asleep = null;
        }

        /// The active pickups under `root` that the search has not seen (a
        /// scene that loaded again, the plane wreck): added to it. How many.
        public int AddToSearch(GameObject root)
        {
            Type pickUp = GameBridge.FindGameType("TheForest.Items.World.PickUp");
            if (_search == null || pickUp == null || root == null) return 0;
            int n = 0;
            Component[] under = root.GetComponentsInChildren(pickUp, false);
            for (int i = 0; i < under.Length; i++)
            {
                if (!_searched.Add(under[i])) continue;
                _search.Add(under[i]);
                n++;
            }
            return n;
        }

        /// Runs one of the removals below on the search made before, not a
        /// new one.
        public int Shared(Func<int> removal)
        {
            _useSearch = _search != null;
            try { return removal(); }
            finally { _useSearch = false; }
        }

        private UnityEngine.Object[] Loaded(Type pickUp)
        {
            return _useSearch ? _search.ToArray() : UnityEngine.Object.FindObjectsOfType(pickUp);
        }

        /// Destroys loaded world pickups (no identifier) that the capture
        /// did not list and whose item `remove` accepts - severed limbs and
        /// heads left by kills since the capture (author's v0.24.11 log:
        /// `Head x1, Arm x1` not at capture after a restore). Returns how many.
        public int RemoveNew(HashSet<string> present, Func<int, bool> remove)
        {
            if (_destroyTarget == null || _itemId == null) return 0;
            Type pickUp = GameBridge.FindGameType("TheForest.Items.World.PickUp");
            if (pickUp == null) return 0;

            int n = 0;
            UnityEngine.Object[] all = Loaded(pickUp);
            for (int i = 0; i < all.Length; i++)
            {
                Component c = all[i] as Component;
                if (c == null) continue;
                int id;
                try { id = (int)_itemId.GetValue(c); }
                catch (Exception) { continue; }
                if (!remove(id)) continue;

                GameObject target = null;
                try { target = _destroyTarget.GetValue(c) as GameObject; }
                catch (Exception) { }
                if (target == null) target = c.gameObject;
                if (!target.activeInHierarchy || HasIdentifier(target)) continue;
                if (present.Contains(KeyFor(c, target))) continue;

                UnityEngine.Object.Destroy(target);
                n++;
            }
            return n;
        }

        // ---- T-0416: the scene roots a Quick load leaves or moves ----------

        private static bool _rootTypesLoaded;
        private static Type _fakeParentType, _heldIdType;
        private static Type[] _markerTypes;     // destroyAfter, Molotov, Bomb, Explode, FlareWeapon, effigyRangeDetect
        private static readonly string[] MarkerNames = { "destroyAfter", "Molotov", "Bomb", "Explode", "FlareWeapon", "effigyRangeDetect" };
        private static List<object> _pools;
        private static MethodInfo _isSpawned;
        private static bool _poolWarned;

        private static void LoadRootTypes()
        {
            if (_rootTypesLoaded) return;
            _rootTypesLoaded = true;
            _fakeParentType = GameBridge.FindGameType("TheForest.Utils.FakeParent");
            _heldIdType = GameBridge.FindGameType("TheForest.Items.Inventory.HeldItemIdentifier");   // ILScan
            _markerTypes = new Type[MarkerNames.Length];
            for (int i = 0; i < MarkerNames.Length; i++)
            {
                _markerTypes[i] = GameBridge.FindGameType(MarkerNames[i]);
                if (_markerTypes[i] == null) _log.LogWarning("PickupKeeper: game type '" + MarkerNames[i] + "' not found; things thrown since a capture of that kind stay after a restore.");
            }
        }

        /// The game's spawn pools (PoolManager.Pools values); false when they
        /// cannot be read, then nothing is judged "not pooled".
        private static bool LoadPools()
        {
            _pools = null;
            _isSpawned = null;
            try
            {
                Type pm = GameBridge.FindGameType("PathologicalGames.PoolManager");
                Type sp = GameBridge.FindGameType("PathologicalGames.SpawnPool");
                if (pm == null || sp == null) throw new Exception("pool types not found");
                _isSpawned = sp.GetMethod("IsSpawned", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(Transform) }, null);
                BindingFlags st = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                object dict = null;
                FieldInfo f = pm.GetField("Pools", st);
                if (f != null) dict = f.GetValue(null);
                else
                {
                    PropertyInfo p = pm.GetProperty("Pools", st);
                    if (p != null) dict = p.GetValue(null, null);
                }
                System.Collections.IEnumerable en = dict as System.Collections.IEnumerable;
                if (_isSpawned == null || en == null) throw new Exception("PoolManager.Pools / SpawnPool.IsSpawned not readable");
                List<object> list = new List<object>();
                foreach (object e in en)
                {
                    if (e == null) continue;
                    object pool = e;
                    if (!sp.IsInstanceOfType(e))
                    {
                        PropertyInfo v = e.GetType().GetProperty("Value");
                        pool = v != null ? v.GetValue(e, null) : null;
                    }
                    if (pool != null) list.Add(pool);
                }
                _pools = list;
                return true;
            }
            catch (Exception ex)
            {
                if (!_poolWarned) { _poolWarned = true; _log.LogWarning("PickupKeeper: spawn pools unreadable (" + ex.Message + "); things thrown since a capture are left alone."); }
                return false;
            }
        }

        private static bool IsPooled(Transform t)
        {
            if (_pools == null) return false;
            for (int i = 0; i < _pools.Count; i++)
            {
                try { if ((bool)_isSpawned.Invoke(_pools[i], new object[] { t })) return true; }
                catch (Exception) { }
            }
            return false;
        }

        /// The PickUp below root `r` that is aimed at the root (its destroy
        /// target), not a live animal's; null when none.
        private static Component RootPickup(GameObject r, Type pickUp, FieldInfo despawn)
        {
            Component[] pickups = r.GetComponentsInChildren(pickUp, true);
            for (int k = 0; k < pickups.Length; k++)
            {
                Component c = pickups[k];
                try
                {
                    if (despawn != null && (bool)despawn.GetValue(c)) continue;
                    GameObject target = _destroyTarget.GetValue(c) as GameObject;
                    if (target == null ? c.gameObject == r : target == r) return c;
                }
                catch (Exception) { }
            }
            return null;
        }

        /// Takes away what lies at the scene's root since `mark` (SpawnMark), is of this item and within `reach` of one of these places.
        public static int RemoveSince(int mark, int item, List<Vector3> places, float reach)
        {
            if (_destroyTarget == null || _itemId == null || _uniqueIdType == null || places.Count == 0) return 0;
            Type pickUp = GameBridge.FindGameType("TheForest.Items.World.PickUp");
            if (pickUp == null) return 0;
            int n = 0;
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                Scene scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    GameObject r = roots[i];
                    if (r == null || !SpawnMark.IsAfter(r.GetInstanceID(), mark) || RemadeFrom.ContainsKey(r.GetInstanceID()) || !IsRootCandidate(r, null)) continue;
                    bool near = false;
                    for (int k = 0; !near && k < places.Count; k++) near = (r.transform.position - places[k]).sqrMagnitude < reach * reach;
                    if (!near) continue;
                    Component hit = RootPickup(r, pickUp, null);
                    if (hit == null || (int)_itemId.GetValue(hit) != item) continue;
                    UnityEngine.Object.Destroy(r);
                    n++;
                }
            }
            return n;
        }

        private static bool IsRootCandidate(GameObject r, Transform player)
        {
            if (r == null || !r.activeInHierarchy) return false;
            if (player != null && r.transform == player.root) return false;
            if (r.GetComponent(_uniqueIdType) != null) return false;
            if (_coopAnimalType != null && r.GetComponent(_coopAnimalType) != null) return false;
            return true;
        }

        // ---- T-0418: despawn timers and copies made again ----------------

        // Never throws into the game. Root copies only (effects are children
        // or short-lived), scaled time only (Invoke counts Time.time).
        private static void DestroyAfterStartPostfix(object __instance)
        {
            try
            {
                MonoBehaviour mb = __instance as MonoBehaviour;
                if (mb == null || (bool)_useUnscaled.GetValue(mb)) return;
                if (mb.transform.parent != null)
                {
                    if ((float)_destroyDistance.GetValue(mb) > 0f && LoosePickup(mb) != null) HungTimers.Add(mb);
                    return;
                }
                TimerStart s;
                s.Comp = mb;
                s.At = Time.time;
                TimerStarts[mb.GetInstanceID()] = s;
                if (TimerStarts.Count >= _timerPruneAt) PruneTimerStarts();
            }
            catch (Exception) { }
        }

        /// The pickup this timer would destroy; null when it is another thing's (an effect), or the save's.
        private static Component LoosePickup(MonoBehaviour timer)
        {
            if (_pickUpType == null || _destroyTarget == null) return null;
            Component c = timer.GetComponentInChildren(_pickUpType, true);
            if (c == null) return null;
            GameObject target = _destroyTarget.GetValue(c) as GameObject;
            return (target == null ? c.gameObject : target) == timer.gameObject ? c : null;
        }

        // The game's timer on a loose pickup (game-notes *A dropped copy's despawn timer*): from
        // the first minute on, every ten seconds, it goes if the player is some way off. Never throws into the game.
        //   under a replay  nothing goes: the watcher's body stands at the start, the run's runner may
        //                   stand beside it (T-2606). What went in the run is in the run (Game/WorldWatch).
        //   else            one that hangs under something is hidden, not destroyed, as a taken one is.
        private static bool DestroyMePrefix(MonoBehaviour __instance)
        {
            try
            {
                float reach = (float)_destroyDistance.GetValue(__instance);
                if (reach <= 0f || (bool)_useUnscaled.GetValue(__instance)) return true;
                Component pickup = LoosePickup(__instance);
                if (pickup == null) return true;
                if (StandStill.PutOff(__instance, DestroyMe, DespawnTimer.Interval)) return false;
                GameObject target = __instance.gameObject;
                if (!Armed || target.transform.parent == null || !target.activeSelf || HasIdentifier(target)) return true;
                Transform player = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Transform") as Transform;
                if (player == null || !DespawnTimer.Goes((player.position - target.transform.position).magnitude, reach)) return true;
                Taken t = new Taken();
                t.Pickup = pickup;
                t.Target = target;
                t.Key = KeyFor(pickup, target);
                t.At = Now();
                t.ByTimer = true;
                target.SetActive(false);        // ends the timer too
                TakenList.Add(t);
                return false;
            }
            catch (Exception) { return true; }
        }

        /// Every timer that DestroyMePrefix may put off, at the end of a replay that began at `from`: that time counts for none of them.
        public static void LooseTimers(List<MonoBehaviour> into, float from)
        {
            into.Clear();
            for (int i = 0; i < HungTimers.Count; i++) if (HungTimers[i] != null) into.Add(HungTimers[i]);
            foreach (KeyValuePair<int, TimerStart> kv in TimerStarts)
                if (kv.Value.Comp != null && (float)_destroyDistance.GetValue(kv.Value.Comp) > 0f && LoosePickup(kv.Value.Comp) != null) into.Add(kv.Value.Comp);
            // Their ages too: a capture writes them down.
            for (int i = 0; i < into.Count; i++)
            {
                TimerStart s;
                int id = into[i].GetInstanceID();
                if (!TimerStarts.TryGetValue(id, out s)) continue;
                s.At += Time.time - Mathf.Max(from, s.At);
                TimerStarts[id] = s;
            }
        }

        /// After a Quick load: each loose pickup that hangs under something has its whole minute
        /// again. Its age at the capture is not known, and the next look could come at any of the
        /// ten seconds after it: gone at the start of one run, there in the next, or in its replay.
        public static void RenewHung()
        {
            int n = 0;
            for (int i = HungTimers.Count - 1; i >= 0; i--)
            {
                MonoBehaviour mb = HungTimers[i];
                if (mb == null) { HungTimers.RemoveAt(i); continue; }
                if (!mb.gameObject.activeInHierarchy) continue;
                try
                {
                    StandStill.ForgetCalls(mb);
                    mb.CancelInvoke(DestroyMe);
                    mb.InvokeRepeating(DestroyMe, (float)_destroyTime.GetValue(mb), DespawnTimer.Interval);
                    n++;
                }
                catch (Exception) { }
            }
            int away = 0;
            for (int i = 0; i < TakenList.Count; i++) if (TakenList[i].ByTimer) away++;
            if (n + away > 0) _log.LogInfo("PickupKeeper: " + n + " stick(s) of cut saplings and the like lie for a minute again, " + _clearedAway + " of them put back after the game had cleared them away, " + away + " not at this capture stay away.");
            _clearedAway = 0;
        }

        private static void PruneTimerStarts()
        {
            for (int i = HungTimers.Count - 1; i >= 0; i--) if (HungTimers[i] == null) HungTimers.RemoveAt(i);
            DeadTimerKeys.Clear();
            foreach (KeyValuePair<int, TimerStart> kv in TimerStarts)
                if (kv.Value.Comp == null) DeadTimerKeys.Add(kv.Key);
            for (int i = 0; i < DeadTimerKeys.Count; i++) TimerStarts.Remove(DeadTimerKeys[i]);
            DeadTimerKeys.Clear();
            _timerPruneAt = Math.Max(256, TimerStarts.Count * 2);
        }

        /// The root's despawn timer as the capture records it: running with
        /// its age, stopped, or Unread (no scaled-time timer, or no start
        /// recorded).
        private static void ReadTimer(GameObject r, ref DroppedPoses.Pose p)
        {
            p.Timer = DroppedPoses.TimerKind.Unread;
            if (_destroyAfterType == null || _useUnscaled == null) return;
            MonoBehaviour mb = r.GetComponent(_destroyAfterType) as MonoBehaviour;
            if (mb == null || (bool)_useUnscaled.GetValue(mb)) return;
            if (!StandStill.ToCome(mb, DestroyMe)) { p.Timer = DroppedPoses.TimerKind.Stopped; return; }
            TimerStart s;
            if (!TimerStarts.TryGetValue(mb.GetInstanceID(), out s)) return;
            p.Timer = DroppedPoses.TimerKind.Running;
            p.Age = Math.Max(0f, Time.time - s.At);
        }

        /// The item's own drop prefab (ItemDatabase.ItemById(item).
        /// _pickupPrefab); null when it has none or cannot be read.
        private static Transform ItemPrefab(int item)
        {
            if (item <= 0) return null;
            Transform t;
            if (Prefabs.TryGetValue(item, out t) && t != null) return t;
            if (!_prefabLookupLoaded)
            {
                _prefabLookupLoaded = true;
                Type db = GameBridge.FindGameType("TheForest.Items.ItemDatabase");
                // Static (game-notes: bound as an instance method it is never found).
                if (db != null) _itemById = db.GetMethod("ItemById", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(int) }, null);
                if (_itemById == null) _log.LogWarning("PickupKeeper: ItemDatabase.ItemById not found; a restore cannot make a dropped copy gone since the capture again.");
            }
            if (_itemById == null) return null;
            object it;
            try { it = _itemById.Invoke(null, new object[] { item }); }
            catch (Exception) { return null; }                                  // throws on an unknown id
            if (it == null) return null;
            if (_pickupPrefab == null) _pickupPrefab = it.GetType().GetField("_pickupPrefab", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (_pickupPrefab == null) return null;
            t = _pickupPrefab.GetValue(it) as Transform;
            if (t != null) Prefabs[item] = t;
            return t;
        }

        /// The captured id `g` stands for: its own, or the one it was made
        /// again for.
        private static int CapturedId(GameObject g)
        {
            int id = g.GetInstanceID();
            Remade rm;
            return RemadeFrom.TryGetValue(id, out rm) ? rm.CapturedId : id;
        }

        /// `g`'s captured pose: by its own id, else by the id it was made
        /// again for.
        private static bool PoseOf(Dictionary<int, DroppedPoses.Pose> poses, GameObject g, out DroppedPoses.Pose p, out int capturedId)
        {
            int id = g.GetInstanceID();
            Remade rm;
            bool made = RemadeFrom.TryGetValue(id, out rm);
            capturedId = DroppedPoses.StandsFor(poses, _ownWorld, _stateWorld, id, made ? rm.World : null, made ? rm.CapturedId : 0);
            p = new DroppedPoses.Pose();
            return capturedId != 0 && poses.TryGetValue(capturedId, out p);
        }

        private static void NoteTimer(GameObject g, DroppedPoses.Pose p, bool reshown)
        {
            if (g == null || !TimerSeen.Add(g.GetInstanceID())) return;
            TimerCopies.Add(g);
            TimerPoses.Add(p);
            TimerReshown.Add(reshown);
        }

        /// The copy made again at its captured pose, at rest (made there:
        /// one made elsewhere and moved keeps its fall speed - game-notes).
        private static GameObject RemakeCopy(DroppedPoses.Pose p)
        {
            Transform prefab = ItemPrefab(p.Item);
            if (prefab == null) return null;
            GameObject go = UnityEngine.Object.Instantiate(prefab.gameObject, new Vector3(p.X, p.Y, p.Z),
                                                           new Quaternion(p.Qx, p.Qy, p.Qz, p.Qw)) as GameObject;
            if (go == null) return null;
            Rigidbody rb = go.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.Sleep();
            }
            return go;
        }

        /// After a Quick load (the pickups step done, so put-back copies are
        /// shown and re-made ones have run Start): every copy the last
        /// MirrorRoots matched to the capture gets its timer by
        /// DespawnTimer.Decide: `t<age>` resumes from the captured age, `s`
        /// stops it; a file from before T-0418 (no tag at all) gives a fresh
        /// timer to a copy put back or made again and leaves an untouched
        /// one running; `u` (unreadable at the capture) is left. `apply`
        /// false (the load failed) only forgets them. Returns how many were set.
        public static int ResumeTimers(bool apply)
        {
            int n = 0;
            RestoredMark = apply ? _captureMark : -1;
            if (!apply) ForgetSticks();
            _captureMark = -1;
            DeadDrops.WorldInPlace();
            for (int i = 0; i < TakenList.Count; i++) TakenList[i].AtCapture = false;   // of that restore alone
            try
            {
                if (!apply || _destroyAfterType == null || _destroyTime == null || _destroyDistance == null || _useUnscaled == null) return 0;
                for (int i = 0; i < TimerCopies.Count; i++)
                {
                    GameObject go = TimerCopies[i];
                    DroppedPoses.Pose p = TimerPoses[i];
                    DespawnTimer.Plan plan = DespawnTimer.Decide(p.Timer, TimerReshown[i]);
                    if (plan == DespawnTimer.Plan.Leave || go == null || !go.activeInHierarchy) continue;
                    try
                    {
                        MonoBehaviour mb = go.GetComponent(_destroyAfterType) as MonoBehaviour;
                        if (mb == null || (bool)_useUnscaled.GetValue(mb)) continue;
                        StandStill.ForgetCalls(mb);
                        mb.CancelInvoke(DestroyMe);
                        if (plan != DespawnTimer.Plan.Stop)
                        {
                            // Fresh (file from before T-0418, T-0423): from now.
                            float age = plan == DespawnTimer.Plan.Resume ? p.Age : 0f;
                            float time = (float)_destroyTime.GetValue(mb);
                            bool repeating = (float)_destroyDistance.GetValue(mb) > 0f;
                            float next = DespawnTimer.NextCheck(age, time, repeating);
                            if (repeating) mb.InvokeRepeating(DestroyMe, next, DespawnTimer.Interval);
                            else mb.Invoke(DestroyMe, next);
                            TimerStart s;
                            s.Comp = mb;
                            s.At = Time.time - age;
                            TimerStarts[mb.GetInstanceID()] = s;
                        }
                        n++;
                    }
                    catch (Exception) { }
                }
            }
            finally
            {
                TimerCopies.Clear();
                TimerPoses.Clear();
                TimerReshown.Clear();
                TimerSeen.Clear();
            }
            return n;
        }

        /// T-0416, at a capture: the pose of every loose world item at a
        /// scene root (what MirrorRoots matches), as a `dropped` line (Data/
        /// DroppedPoses), so a restore can move a copy that rolled back.
        public static string CaptureDropped(Transform player)
        {
            try
            {
                if (_destroyTarget == null || _itemId == null || _uniqueIdType == null) return "";
                Type pickUp = GameBridge.FindGameType("TheForest.Items.World.PickUp");
                if (pickUp == null) return "";
                FieldInfo despawn = pickUp.GetField("_poolManagerDespawnCreature", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                LoadRootTypes();
                bool pools = LoadPools();
                PruneTimerStarts();
                List<KeyValuePair<int, DroppedPoses.Pose>> list = new List<KeyValuePair<int, DroppedPoses.Pose>>();
                for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++)
                {
                    UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
                    if (!scene.isLoaded) continue;
                    GameObject[] roots = scene.GetRootGameObjects();
                    for (int i = 0; i < roots.Length; i++)
                    {
                        GameObject r = roots[i];
                        if (!IsRootCandidate(r, player)) continue;
                        Component hit = RootPickup(r, pickUp, despawn);
                        if (hit == null) continue;
                        if (pools && IsPooled(r.transform)) continue;
                        DroppedPoses.Pose p = new DroppedPoses.Pose();
                        try { p.Item = (int)_itemId.GetValue(hit); } catch (Exception) { }
                        Vector3 pos = r.transform.position;
                        Quaternion q = r.transform.rotation;
                        p.X = pos.x; p.Y = pos.y; p.Z = pos.z;
                        p.Qx = q.x; p.Qy = q.y; p.Qz = q.z; p.Qw = q.w;
                        // T-0418: made at runtime from the item's own drop
                        // prefab (FakeDrop, an inventory drop): a restore can
                        // make it again if it is gone by then.
                        int rid = r.GetInstanceID();
                        if (rid < 0)
                        {
                            Transform prefab = ItemPrefab(p.Item);
                            p.Remake = prefab != null && r.name == prefab.name + "(Clone)";
                        }
                        try { ReadTimer(r, ref p); } catch (Exception) { p.Timer = DroppedPoses.TimerKind.Unread; }
                        list.Add(new KeyValuePair<int, DroppedPoses.Pose>(rid, p));
                    }
                }
                AddHung(list);
                return DroppedPoses.Format(list);
            }
            catch (Exception ex)
            {
                _log.LogWarning("Savestate capture: recording loose items failed: " + ex.Message);
                return "";
            }
        }

        // A cut sapling's sticks lie at no root; known by their ids all the same, as somebody walks
        // into them or their timer hides them after the capture (I-1277). A pool's own (greebles) not:
        // the pool uses the same object again elsewhere. Their age is not kept (RenewHung).
        private static void AddHung(List<KeyValuePair<int, DroppedPoses.Pose>> list)
        {
            for (int i = 0; i < HungTimers.Count; i++)
            {
                MonoBehaviour mb = HungTimers[i];
                if (mb == null || !Hung(mb.gameObject) || !mb.gameObject.activeInHierarchy) continue;
                Component pickup = LoosePickup(mb);
                if (pickup == null || HasIdentifier(mb.gameObject)) continue;
                DroppedPoses.Pose p = new DroppedPoses.Pose();
                try { p.Item = (int)_itemId.GetValue(pickup); } catch (Exception) { }
                Vector3 pos = mb.transform.position;
                Quaternion q = mb.transform.rotation;
                p.X = pos.x; p.Y = pos.y; p.Z = pos.z;
                p.Qx = q.x; p.Qy = q.y; p.Qz = q.z; p.Qw = q.w;
                p.Timer = DroppedPoses.TimerKind.Unread;
                p.Hangs = true;
                list.Add(new KeyValuePair<int, DroppedPoses.Pose>(CapturedId(mb.gameObject), p));
            }
        }

        /// A restore cut a sapling again; its new cut model drops new sticks (SettleSticks).
        public static void NewCut(GameObject cut) { if (cut != null && StickPlaces.Count > 0) NewCuts.Add(cut); }

        private struct Loose
        {
            public Component Pickup;
            public GameObject Stick;
            public Taken Hidden;    // null: it lies there
            public bool New;        // of a cut this restore made
        }

        /// Once a restore has its saplings standing or cut. A captured stick is nowhere any more when an earlier
        /// capture, with the sapling standing, was restored since; and in a capture from another world (the game
        /// started again, a Full load) no id tells. So whatever lies or is kept hidden there and is not the
        /// capture's own takes those places, nearest first, one that lies there before a hidden one, and in the same
        /// world stands for the captured one from then on. What is left over there goes: hidden, as another capture
        /// may have it; a new cut's destroyed. Returns how many new cuts were settled. A capture
        /// that lists no such sticks (one from before T-2609 too) says nothing: SavestateModule removes by its list.
        public static int SettleSticks()
        {
            if (StickPlaces.Count == 0) { ForgetSticks(); return 0; }
            List<Loose> all = new List<Loose>();
            int settled = 0;
            for (int i = 0; i < NewCuts.Count; i++)
            {
                if (!NearSticks(NewCuts[i].transform.position)) continue;
                settled++;
                Component[] timers = NewCuts[i].GetComponentsInChildren(_destroyAfterType, true);
                for (int k = 0; k < timers.Length; k++) AddLoose(all, timers[k] as MonoBehaviour, true);
            }
            for (int i = 0; i < HungTimers.Count; i++)
                if (HungTimers[i] != null && !OwnSticks.Contains(HungTimers[i].gameObject.GetInstanceID())) AddLoose(all, HungTimers[i], false);

            List<PickupMatch.Entry> gone = new List<PickupMatch.Entry>(), have = new List<PickupMatch.Entry>();
            List<int> ids = new List<int>();
            List<bool> last = new List<bool>();
            foreach (KeyValuePair<int, DroppedPoses.Pose> kv in GoneSticks)
            {
                PickupMatch.Entry e;
                e.Id = kv.Value.Item;
                e.Position = new Vector3(kv.Value.X, kv.Value.Y, kv.Value.Z);
                gone.Add(e);
                ids.Add(kv.Key);
            }
            for (int i = 0; i < all.Count; i++)
            {
                PickupMatch.Entry e;
                e.Id = 0;
                try { e.Id = (int)_itemId.GetValue(all[i].Pickup); } catch (Exception) { }
                e.Position = all[i].Stick.transform.position;
                have.Add(e);
                last.Add(all[i].Hidden != null);
            }
            int[] place = PickupMatch.TakePlaces(gone, have, last, SticksNear);
            int now = all.Count > 0 ? Now() : -1;
            for (int i = 0; i < all.Count; i++)
            {
                Loose l = all[i];
                if (place[i] < 0)
                {
                    if (l.Hidden != null) continue;
                    if (l.New) { UnityEngine.Object.Destroy(l.Stick); continue; }
                    if (!NearSticks(l.Stick.transform.position)) continue;
                    Taken t = new Taken();
                    t.Pickup = l.Pickup;
                    t.Target = l.Stick;
                    t.Key = KeyFor(l.Pickup, l.Stick);
                    t.At = now;
                    t.Spare = true;
                    l.Stick.SetActive(false);
                    TakenList.Add(t);
                    continue;
                }
                PutBack(l.Stick.transform, GoneSticks[ids[place[i]]]);
                if (l.Hidden != null)
                {
                    l.Hidden.Key = KeyFor(l.Pickup, l.Stick);
                    ShowAgain(l.Hidden, now);
                    TakenList.Remove(l.Hidden);
                }
                if (!_ownWorld) continue;
                Remade rm = new Remade();
                rm.Copy = l.Stick;
                rm.CapturedId = ids[place[i]];
                rm.World = _stateWorld;
                RemadeFrom[l.Stick.GetInstanceID()] = rm;
            }
            ForgetSticks();
            return settled;
        }

        private static void AddLoose(List<Loose> all, MonoBehaviour timer, bool isNew)
        {
            if (timer == null || !Hung(timer.gameObject) || HasIdentifier(timer.gameObject)) return;
            Loose l = new Loose();
            l.Pickup = LoosePickup(timer);
            l.Stick = timer.gameObject;
            l.New = isNew;
            if (l.Pickup == null) return;
            for (int i = 0; i < TakenList.Count && l.Hidden == null; i++) if (ReferenceEquals(TakenList[i].Target, l.Stick)) l.Hidden = TakenList[i];
            if (l.Hidden == null && !l.Stick.activeSelf) return;
            all.Add(l);
        }

        private static bool NearSticks(Vector3 at)
        {
            for (int i = 0; i < StickPlaces.Count; i++)
            {
                Vector3 off = StickPlaces[i] - at;
                if (off.x * off.x + off.z * off.z <= SticksNear * SticksNear) return true;
            }
            return false;
        }

        /// That restore is over.
        public static void ForgetSticks()
        {
            GoneSticks.Clear();
            StickPlaces.Clear();
            OwnSticks.Clear();
            NewCuts.Clear();
        }

        private static bool IsKept(Component pickup)
        {
            for (int i = 0; i < TakenList.Count; i++) if (ReferenceEquals(TakenList[i].Pickup, pickup)) return true;
            return false;
        }

        private static bool IsTaken(GameObject g)
        {
            for (int i = 0; i < TakenList.Count; i++) if (ReferenceEquals(TakenList[i].Target, g)) return true;
            return false;
        }

        private static bool Hung(GameObject g) { return g.transform.parent != null && g.transform.root.name != "Pooling"; }

        private static bool PutBack(Transform t, DroppedPoses.Pose p)
        {
            Vector3 pos = t.position;
            Quaternion q = t.rotation;
            bool off = DroppedPoses.Differs(p, pos.x, pos.y, pos.z, q.x, q.y, q.z, q.w);
            if (!off) return false;
            t.position = new Vector3(p.X, p.Y, p.Z);
            t.rotation = new Quaternion(p.Qx, p.Qy, p.Qz, p.Qw);
            Rigidbody rb = t.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic && t.gameObject.activeInHierarchy)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.Sleep();
            }
            return true;
        }

        /// What one root walk did (T-0416).
        public sealed class MirrorResult
        {
            public int Items;                                   // made since the capture, removed (T-0411)
            public int Thrown;                                  // bombs, flares, molotovs ... removed
            public int Moved;                                   // copies put back where they lay
            public int Remade;                                  // copies gone since, made again (T-0418)
            public Dictionary<int, int> ItemCounts = new Dictionary<int, int>();
            public Dictionary<string, int> ThrownCounts = new Dictionary<string, int>();
            public Dictionary<int, int> RemadeCounts = new Dictionary<int, int>();
        }

        /// One walk over the scene roots at a restore, before the load.
        /// T-0411: destroys world items made after the capture (a full-
        /// inventory take's Stick_Dynamic copy and kin): the root has no
        /// identifier, a lower instance id than `threshold`, and a PickUp
        /// below it whose destroy target is the root. A live animal is never
        /// one (T-0415): a rabbit (rabbitGo, from the creatures pool, which
        /// leaves it at the root) carries an inactive 'Rabbit Alive' PickUp
        /// aimed at itself; destroying it left dead entries in its spawn zone
        /// and the pool.
        /// T-0416: also destroys things thrown since (lit flare, molotov,
        /// bomb and its blast: a root, no PickUp, not pooled, whose own
        /// component is one the game destroys it with on a timer), and, with
        /// `dropped` (the capture's line), puts
        /// copies that moved since back at their captured pose - the ones
        /// taken since too (their kept key is recomputed so the restore
        /// matches the capture's).
        /// T-0418: a copy of the item's own drop prefab that the capture had
        /// and that is gone (the game's despawn timer, or an older restore
        /// removed it) is made again at its pose; it then stands for the
        /// captured id in later restores. Every matched copy is noted for
        /// ResumeTimers after the load.
        /// T-0450: also for a capture of another world (threshold 0: a Full load since, the game started again):
        /// there only what a restore of it made again (`world`, the one it was made in) is its own, all else goes
        /// and what it had is made again. It used to lose the copies its own Full load had made.
        public static MirrorResult MirrorRoots(int threshold, Transform player, string dropped, string world)
        {
            MirrorResult res = new MirrorResult();
            _captureMark = TakenSpans.OfInstanceId(threshold);
            TimerCopies.Clear();
            TimerPoses.Clear();
            TimerReshown.Clear();
            TimerSeen.Clear();
            ForgetSticks();
            if (_destroyTarget == null || _itemId == null || _uniqueIdType == null) return res;
            Type pickUp = GameBridge.FindGameType("TheForest.Items.World.PickUp");
            if (pickUp == null) return res;
            FieldInfo despawn = pickUp.GetField("_poolManagerDespawnCreature", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            LoadRootTypes();
            Dictionary<int, DroppedPoses.Pose> poses = null;
            if (threshold != SpawnMark.Unknown && !string.IsNullOrEmpty(dropped)) poses = DroppedPoses.Parse(dropped);
            if (poses != null && poses.Count == 0) poses = null;
            _ownWorld = poses != null && SpawnMark.IsSameWorld(threshold);
            _stateWorld = world ?? "";
            if (poses != null)
                foreach (KeyValuePair<int, DroppedPoses.Pose> kv in poses)
                {
                    if (!kv.Value.Hangs) continue;
                    GoneSticks[kv.Key] = kv.Value;
                    StickPlaces.Add(new Vector3(kv.Value.X, kv.Value.Y, kv.Value.Z));
                }

            // Copies made again that are gone since (a Full load, a despawn).
            if (RemadeFrom.Count > 0)
            {
                List<int> gone = new List<int>();
                foreach (KeyValuePair<int, Remade> kv in RemadeFrom) if (kv.Value.Copy == null) gone.Add(kv.Key);
                for (int i = 0; i < gone.Count; i++) RemadeFrom.Remove(gone[i]);
            }

            // Copies taken again after the capture are kept hidden and stay so,
            // whatever its list says of their place - but not one made again for a
            // captured copy. Not forgotten: another capture may have had them (T-0450).
            for (int t = TakenList.Count - 1; t >= 0; t--)
            {
                GameObject tg = TakenList[t].Target;
                DroppedPoses.Pose p;
                int cid;
                if (tg != null && tg.transform.parent == null && SpawnMark.IsAfter(tg.GetInstanceID(), threshold) &&
                    !(poses != null && PoseOf(poses, tg, out p, out cid)))
                {
                    if (tg.activeSelf) TakenList.RemoveAt(t); else TakenList[t].Away = true;
                }
            }
            // A copy that rolled and was then taken: put back where it lay and
            // re-keyed, so Restore(present) finds the capture's key.
            if (poses != null)
            {
                for (int t = 0; t < TakenList.Count; t++)
                {
                    Taken tk = TakenList[t];
                    if (tk.Target == null || tk.Pickup == null || (tk.Target.transform.parent != null && !Hung(tk.Target))) continue;
                    DroppedPoses.Pose p;
                    int cid;
                    if (!PoseOf(poses, tk.Target, out p, out cid)) continue;
                    try
                    {
                        if (PutBack(tk.Target.transform, p)) res.Moved++;
                        tk.Key = KeyFor(tk.Pickup, tk.Target);
                        tk.AtCapture = true;
                    }
                    catch (Exception) { }
                }
                // The ones under a cut sapling that still lie there, pushed since.
                for (int i = 0; _ownWorld && i < HungTimers.Count; i++)
                {
                    DroppedPoses.Pose p;
                    int cid;
                    MonoBehaviour mb = HungTimers[i];
                    if (mb == null || !Hung(mb.gameObject) || !PoseOf(poses, mb.gameObject, out p, out cid)) continue;
                    if (!mb.gameObject.activeSelf && !IsTaken(mb.gameObject)) continue;
                    if (!GoneSticks.Remove(cid)) continue;   // another one stands for it already
                    OwnSticks.Add(mb.gameObject.GetInstanceID());
                    if (mb.gameObject.activeSelf && PutBack(mb.transform, p)) res.Moved++;
                }
            }

            // The captured ids still in the world (hidden ones too).
            HashSet<int> present = poses != null ? new HashSet<int>() : null;
            bool poolsRead = false, poolsOk = false;
            for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++)
            {
                UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    GameObject r = roots[i];
                    if (r == null) continue;
                    DroppedPoses.Pose pose;
                    int capturedId;
                    if (poses != null && PoseOf(poses, r, out pose, out capturedId))
                    {
                        present.Add(capturedId);
                        NoteTimer(r, pose, !r.activeInHierarchy);
                        if (r.activeInHierarchy && PutBack(r.transform, pose)) res.Moved++;
                        continue;
                    }
                    if (!SpawnMark.IsAfter(r.GetInstanceID(), threshold)) continue;
                    if (!IsRootCandidate(r, player)) continue;
                    Component hit = RootPickup(r, pickUp, despawn);
                    if (hit != null)
                    {
                        int id = 0;
                        try { id = (int)_itemId.GetValue(hit); } catch (Exception) { }
                        UnityEngine.Object.Destroy(r);
                        int have;
                        res.ItemCounts.TryGetValue(id, out have);
                        res.ItemCounts[id] = have + 1;
                        res.Items++;
                        continue;
                    }

                    // Not an item: a thrown thing, by the root's own component.
                    if (_fakeParentType != null && r.GetComponent(_fakeParentType) != null) continue;
                    if (_heldIdType != null && r.GetComponent(_heldIdType) != null) continue;
                    bool[] has = new bool[MarkerNames.Length];
                    bool any = false;
                    for (int m = 0; m < has.Length; m++)
                    {
                        has[m] = _markerTypes[m] != null && r.GetComponent(_markerTypes[m]) != null;
                        any |= has[m];
                    }
                    string kind = DroppedPoses.ThrownKind(has[2], has[3], has[1], has[4], r.name.StartsWith("FlareSpawn", StringComparison.Ordinal), any);
                    if (kind.Length == 0) continue;
                    if (!poolsRead) { poolsRead = true; poolsOk = LoadPools(); }
                    if (!poolsOk || IsPooled(r.transform)) continue;
                    UnityEngine.Object.Destroy(r);
                    int n;
                    res.ThrownCounts.TryGetValue(kind, out n);
                    res.ThrownCounts[kind] = n + 1;
                    res.Thrown++;
                }
            }

            // T-0418: captured copies gone since, made again where they lay.
            if (poses != null)
            {
                List<int> remake = DroppedPoses.ToRemake(poses, present);
                RemakeAll(poses, remake, res);
            }
            return res;
        }

        private static void RemakeAll(Dictionary<int, DroppedPoses.Pose> poses, List<int> remake, MirrorResult res)
        {
            for (int i = 0; i < remake.Count; i++)
            {
                DroppedPoses.Pose p = poses[remake[i]];
                GameObject copy = null;
                try { copy = RemakeCopy(p); }
                catch (Exception ex) { _log.LogWarning("PickupKeeper: could not make item " + p.Item + " again: " + ex.Message); }
                if (copy == null) continue;
                Remade rm = new Remade();
                rm.Copy = copy;
                rm.CapturedId = remake[i];
                rm.World = _stateWorld;
                RemadeFrom[copy.GetInstanceID()] = rm;
                NoteTimer(copy, p, true);
                int had;
                res.RemadeCounts.TryGetValue(p.Item, out had);
                res.RemadeCounts[p.Item] = had + 1;
                res.Remade++;
            }
        }

        /// T-0422: after a Full load every runtime copy is gone with the
        /// scene; make each captured `p` pose again (no world check: the
        /// poses are positions). Call ResumeTimers a frame later. `world`: the
        /// one the capture was made in, so its next Quick load knows them.
        public static MirrorResult RemakeAfterLoad(string dropped, string world)
        {
            MirrorResult res = new MirrorResult();
            _stateWorld = world ?? "";
            TimerCopies.Clear();
            TimerPoses.Clear();
            TimerReshown.Clear();
            TimerSeen.Clear();
            if (string.IsNullOrEmpty(dropped)) return res;
            List<int> gone = new List<int>();
            foreach (KeyValuePair<int, Remade> kv in RemadeFrom) if (kv.Value.Copy == null) gone.Add(kv.Key);
            for (int i = 0; i < gone.Count; i++) RemadeFrom.Remove(gone[i]);
            Dictionary<int, DroppedPoses.Pose> poses = DroppedPoses.Parse(dropped);
            if (poses == null || poses.Count == 0) return res;
            RemakeAll(poses, DroppedPoses.ToRemake(poses, null), res);
            return res;
        }

        /// After a Quick load: loaded world pickups (no identifier) of an
        /// item `item` accepts, where `where` accepts the target, that the
        /// capture does not account for - by item, nearest first within
        /// MatchNear, then (`farToo`) any left over: logs from trees and
        /// sticks from saplings cut since the capture (NatureKeeper). Logs
        /// roll, so not by exact key. A pooled one (Pooling/Pool_PickUps/
        /// Log(Clone)) goes back to its pool the game's way; others are
        /// destroyed. Returns how many.
        public int RemoveExtra(HashSet<string> present, Func<int, bool> item, Func<GameObject, bool> where, bool farToo)
        {
            return RemoveExtra(present, item, where, farToo, null);
        }

        /// As above; `counts` (optional) gets item id -> how many removed.
        public int RemoveExtra(HashSet<string> present, Func<int, bool> item, Func<GameObject, bool> where, bool farToo,
                               Dictionary<int, int> counts)
        {
            if (_destroyTarget == null || _itemId == null) return 0;
            Type pickUp = GameBridge.FindGameType("TheForest.Items.World.PickUp");
            if (pickUp == null) return 0;

            List<PickupMatch.Entry> captured = new List<PickupMatch.Entry>();
            foreach (string key in present)
            {
                PickupMatch.Entry e;
                if (PickupMatch.TryParse(key, out e) && item(e.Id)) captured.Add(e);
            }

            List<Component> pickups = new List<Component>();
            List<GameObject> targets = new List<GameObject>();
            List<PickupMatch.Entry> live = new List<PickupMatch.Entry>();
            List<bool> removable = new List<bool>();
            HashSet<string> seen = new HashSet<string>();
            UnityEngine.Object[] all = Loaded(pickUp);
            for (int i = 0; i < all.Length; i++)
            {
                Component c = all[i] as Component;
                if (c == null) continue;
                PickupMatch.Entry e;
                e.Id = 0;
                try { e.Id = (int)_itemId.GetValue(c); }
                catch (Exception) { continue; }
                if (!item(e.Id)) continue;
                GameObject target = null;
                try { target = _destroyTarget.GetValue(c) as GameObject; }
                catch (Exception) { }
                if (target == null) target = c.gameObject;
                if (!target.activeInHierarchy || HasIdentifier(target)) continue;
                e.Position = target.transform.position;
                if (!seen.Add(SavestateFile.PickupKey(e.Id, e.Position.x, e.Position.y, e.Position.z))) continue;
                pickups.Add(c);
                targets.Add(target);
                live.Add(e);
                // Every one is matched; only those `where` accepts may go
                // (a greeble stick's captured entry must not account for a
                // new sapling stick beside it).
                removable.Add(where(target));
            }
            bool[] remove = PickupMatch.Removable(captured, live, removable, MatchNear, farToo);

            int n = 0;
            for (int i = 0; i < live.Count; i++)
            {
                if (!remove[i]) continue;
                if (targets[i].transform.root.name == "Pooling" && _clearOut != null)
                {
                    // Not kept for a restore: this one is meant to go.
                    bool armed = Armed;
                    Armed = false;
                    try { _clearOut.Invoke(pickups[i], new object[] { false }); }
                    finally { Armed = armed; }
                }
                else UnityEngine.Object.Destroy(targets[i]);
                if (counts != null)
                {
                    int k;
                    counts.TryGetValue(live[i].Id, out k);
                    counts[live[i].Id] = k + 1;
                }
                n++;
            }
            return n;
        }

        /// After a load restore: a load re-creates every placed pickup
        /// (they are not in the save), so cash, tape etc. taken before the
        /// capture came back (maks, v0.24.25; bridge, 2026-09-24: three
        /// `PickUps/Cash` and a `Tape_Roll` back). Removes the live pickups
        /// the capture's list does not account for (Data/PickupMatch: by
        /// item, nearest first - positions move a little across loads);
        /// placed ones only in scenes that were loaded at capture (the list
        /// covers only those). `counts` gets item id -> how many.
        /// `skipped` (optional, 3 long): kept because they have an
        /// identifier, are clones outside the rule below, or lie in a scene
        /// not loaded at capture. `placedOnly`: pooled clones are never
        /// touched (greeble rocks and zone sticks re-roll, T-0066).
        public int RemoveTakenAfterLoad(HashSet<string> present, ICollection<string> scenesAtCapture, Dictionary<int, int> counts,
                                        int[] skipped, Vector3 capturedAt, bool placedOnly = false)
        {
            if (_destroyTarget == null || _itemId == null) return 0;
            Type pickUp = GameBridge.FindGameType("TheForest.Items.World.PickUp");
            if (pickUp == null) return 0;

            List<PickupMatch.Entry> captured = new List<PickupMatch.Entry>();
            foreach (string key in present)
            {
                PickupMatch.Entry e;
                if (PickupMatch.TryParse(key, out e)) captured.Add(e);
            }

            List<Component> pickups = new List<Component>();
            List<GameObject> targets = new List<GameObject>();
            List<PickupMatch.Entry> live = new List<PickupMatch.Entry>();
            List<bool> layerRock = new List<bool>();
            List<string> paths = new List<string>();
            HashSet<string> seen = new HashSet<string>();
            UnityEngine.Object[] all = Loaded(pickUp);
            for (int i = 0; i < all.Length; i++)
            {
                Component c = all[i] as Component;
                if (c == null) continue;
                GameObject target = null;
                try { target = _destroyTarget.GetValue(c) as GameObject; }
                catch (Exception) { }
                if (target == null) target = c.gameObject;
                if (!target.activeInHierarchy) continue;
                // As Snapshot: the serializer owns these, the capture never
                // lists them - paired, one took a listed pickup's place and
                // that one was removed (bridge: skulls, a Timmy drawing).
                if (HasIdentifier(target)) { if (skipped != null) skipped[0]++; continue; }
                PickupMatch.Entry e;
                e.Id = 0;
                try { e.Id = (int)_itemId.GetValue(c); }
                catch (Exception) { }
                e.Position = target.transform.position;
                // The capture's list is a set of keys: one object with two
                // PickUp components (skulls, a Timmy drawing, a photo) is
                // listed once, so it is matched once here too - counted
                // twice, the "extra" one destroyed the object (bridge,
                // v0.24.53).
                string key = SavestateFile.PickupKey(e.Id, e.Position.x, e.Position.y, e.Position.z);
                if (!seen.Add(key)) continue;
                pickups.Add(c);
                targets.Add(target);
                live.Add(e);
                string path = PathOf(target.transform);
                paths.Add(path);
                layerRock.Add(LayerRocks.IsLayerRock(path));
            }
            // T-0532: layer rocks take no part in the matching (they would
            // claim a zone rock's entry), and are never removed below.
            bool[] matched = PickupMatch.MatchIgnoring(captured, live, layerRock, MatchNear);

            int n = 0;
            for (int i = 0; i < live.Count; i++)
            {
                if (matched[i]) continue;
                Component c = pickups[i];
                GameObject target = targets[i];
                // Pooled greebles (Pool_Greebles/Cash(Clone), Coins(Clone))
                // come back on their seeded spots after a load (maks: cave
                // 5's first pile; bridge: taken cash and coins back at the
                // same positions). A greeble can re-roll its item, so a clone
                // on a spot the capture had anything on stays; and only near
                // the captured spot, where its zone was surely loaded then.
                // A pool's thing can hold several: a berry has a plain name, its bush is
                // the clone. Taken for one placed by hand, berries nobody took were destroyed
                // wherever the runner went after a load (I-1290, T-2264).
                float within = PickupMatch.PoolReach(paths[i]);
                bool clone = within > 0f || target.name.IndexOf("(Clone)", StringComparison.Ordinal) >= 0 ||
                             c.gameObject.name.IndexOf("(Clone)", StringComparison.Ordinal) >= 0;
                if (clone && placedOnly) { if (skipped != null) skipped[1]++; continue; }
                // T-0532: the player's own GreebleLayer rocks (Pooling/
                // Pool_PickUps/Rock_Low(Clone), game-notes) land anew on every spawn and
                // re-roll between Rock and Small Rock, so a live count above
                // the capture's is no sign anything was taken.
                if (clone && layerRock[i]) { if (skipped != null) skipped[1]++; continue; }
                if (clone)
                {
                    if (within <= 0f) within = PickupMatch.CloneReach;
                    bool near = (live[i].Position - capturedAt).sqrMagnitude <= within * within;
                    if (!near || _clearOut == null || PickupMatch.SpotTaken(captured, live[i].Position, SameSpot))
                    { if (skipped != null) skipped[1]++; continue; }
                }
                else if (!scenesAtCapture.Contains(target.scene.name)) { if (skipped != null) skipped[2]++; continue; }

                int k;
                counts.TryGetValue(live[i].Id, out k);
                counts[live[i].Id] = k + 1;
                // A pooled clone goes back to its pool the game's way (as
                // when picked up); a placed pickup is destroyed.
                if (clone)
                {
                    _clearOut.Invoke(c, new object[] { false });
                    TwinPickups.Gone(c, target, Time.time + TwinPickups.GoneFor);          // nor what the game puts up there next (T-2266)
                }
                else UnityEngine.Object.Destroy(target);
                n++;
            }
            return n;
        }

        private const float MatchNear = 2.5f;
        private const float SameSpot = 0.1f;

        private static string KeyFor(Component pickup, GameObject target)
        {
            int id = 0;
            try { if (_itemId != null) id = (int)_itemId.GetValue(pickup); }
            catch (Exception) { }
            Vector3 p = target.transform.position;
            return SavestateFile.PickupKey(id, p.x, p.y, p.z);
        }

        private static bool HasIdentifier(GameObject go)
        {
            Component[] ids = go.GetComponentsInParent(_uniqueIdType, true);
            return ids != null && ids.Length > 0;
        }
    }
}
