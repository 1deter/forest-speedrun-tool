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
    // Far things in a replay (T-1226). The game picks the near or far look
    // of trees, bushes, rocks and pickups, and which zones of small plants
    // show, by PlayerCamLocation.PlayerLoc, which stays at the watcher
    // while the replay camera flies. Lend writes the camera's place there
    // each frame; the watcher's body does not move.
    //
    // The zones' seeds and taken plants are in the watcher's save, and the
    // zones the replay wakes change them (60 of 1,688 on a long run, three
    // taken plants stood again; PC 2026-12-23). So they are kept from the
    // start (Data/ZoneLoan) and given back in the frame the replay ends,
    // zones that still show too: later would undo what the watcher takes
    // by then. The PC proved the writing back, through a save and a load.
    // The game's worker may just then still judge one by the old place: a
    // second look a little later mends those far from the watcher.
    //
    // A zone out of the watcher's reach that shows, or that the worker has marked
    // to show, is hidden both times, changed or not: the game asks it again
    // only once its cell is asked (Game/FarCells, after the second look),
    // and until then it would write marks of its own into a save, or show
    // with a new seed.
    //
    // Not every zone is in the manager's list: up to some 270, clothing and cave
    // suitcases among them, keep their marks to themselves (PC 2026-12-31;
    // their number in the list reads 0, another zone's). They are no part of
    // the manager's save, but the replay wakes and hides them all the same,
    // so they are kept with the rest (T-2851), each asked by itself. Some 40 of
    // them lie in the scenes the game unloads for a cave: they are new objects
    // after a replay that went into one, known again by name and place. Their
    // scene can come back after the replay's end, so those are waited for (T-2854).
    //
    // The sticks and rocks around trees hang on the pool, not on these
    // zones: Game/GreebleKeeper keeps them the same way.
    //
    // A save written meanwhile gets what was kept: the postfix on the
    // manager's OnSerializing, after the game has written its own marks.
    //
    // Nor may it take a plant for taken that the game has yet to put up: the
    // zones round the watcher were hidden meanwhile and fill again, one plant
    // a frame. Filling and Saving mend those marks (I-1350), only while a
    // replay lends or has just ended: at any other time a save is the game's.
    //
    // Not kept: Random.seed, which each zone sets as it shows. So it does
    // wherever a player walks, no run can count on it.
    // ------------------------------------------------------------------
    public sealed class FarViews
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const float LookAgain = 3f;      // game seconds until the second look
        private const float ComesBack = 60f;     // game seconds a zone gone with its scene is waited for
        private const float Settles = 0.5f;      // and after its scene has come: its scripts have started
        private const float FarOff = 100f;       // metres: no zone the watcher can have taken from by then

        private const float Step = 25f;          // metres between the places the watcher was at
        private const float FillsFor = 10f;      // game seconds after a replay in which a zone may still be filling: 600 plants at 60 frames
        private const float NotAsked = 300f;     // metres: past what the watcher sees of plants (165 and the zone's own size), within what the game asks round them (375)

        private struct Zones
        {
            public Component Manager;
            public Array All;       // made anew with its scene: a cave switch
            public Component[] Loose;   // no manager: the zones that keep their own marks, in the order of All
            public string[] Names;      // and what each is known by once its scene has made it anew
            public Vector3[] Places;
            public bool[][] Stood;      // of those that showed at the start: which of its places had its thing
            public byte[][] Were;       // and their marks then
            public int First, Count;
        }

        private static FarViews _one;            // the patches' way here

        private readonly ManualLogSource _log;
        private Harmony _harmony;
        private FieldInfo _all, _plants, _things;
        private Func<Vector3> _place;
        private Action<Vector3> _look;           // PlayerLoc
        private Func<object, int> _seed;
        private Action<object, int> _setSeed;
        private Func<object, byte[]> _states;
        private Action<object, byte[]> _setStates;
        private Func<object, bool> _shows;
        private Func<object, int> _nextUp;       // a zone's next plant to put up
        private Func<object, bool> _next;        // the worker's word: to show
        private Action<object, bool> _setShows, _setNext;
        private Func<object, object> _zoneOf;    // a zone's data -> the zone standing for it, null while its scene is away
        private PropertyInfo _dataOf;
        private MethodInfo _despawn, _clone;

        private readonly List<Zones> _managers = new List<Zones>();
        private readonly Dictionary<object, int> _index = new Dictionary<object, int>();
        private ZoneLoan _loan;
        private bool _lent;
        private float _until, _fillsUntil = -1f;
        private readonly List<object> _filling = new List<object>();       // zones' data, while a save is written
        private readonly List<byte[]> _filled = new List<byte[]>();        // their marks before it
        private readonly List<int> _filledTo = new List<int>();
        private int _back, _restores;
        private Vector3 _own;
        private readonly List<Vector3> _been = new List<Vector3>();   // where the watcher was since the end: what they took there stays taken
        private int _endedAt;
        private bool _looked;                    // the second look is done, only zones without their scene are waited for
        private int _scenes;                     // SceneCache.SceneEvents at the last look for them
        private float _lookAt;
        private readonly List<int> _anew = new List<int>();   // found again just now
        private readonly HashSet<int> _given = new HashSet<int>();   // after the replay's end: once each

        public string Status { get; private set; }

        public FarViews(ManualLogSource log)
        {
            _log = log;
            Status = "not installed";
        }

        /// The game looks from the replay camera.
        public bool Lent { get { return _lent; } }

        public void Install(string harmonyId)
        {
            try
            {
                Type loc = GameBridge.FindGameType("PlayerCamLocation"), manager = GameBridge.FindGameType("GreebleZonesManager"), zone = GameBridge.FindGameType("GreebleZone");
                FieldInfo place = Field(loc, "PlayerLoc"), shows = Field(zone, "currentlyVisible");
                _place = FastField.Static<Vector3>(place);
                _look = FastField.StaticSetter<Vector3>(place);
                _all = Field(manager, "_greebleZonesData");
                _dataOf = zone != null ? zone.GetProperty("Data", Any) : null;
                Type data = _dataOf != null ? _dataOf.PropertyType : null;
                FieldInfo seed = Field(data, "_seed"), states = Field(data, "_instancesState");
                _seed = FastField.Instance<int>(seed);
                _setSeed = FastField.InstanceSetter<int>(seed);
                _states = FastField.Instance<byte[]>(states);
                _setStates = FastField.InstanceSetter<byte[]>(states);
                _plants = Field(zone, "InstanceData");
                _things = Field(zone, "instances");
                _shows = FastField.Instance<bool>(shows);
                _setShows = FastField.InstanceSetter<bool>(shows);
                FieldInfo up = Field(zone, "scheduledSpawnIndex");
                _nextUp = up != null && up.FieldType == typeof(int) ? FastField.Instance<int>(up) : null;
                if (_nextUp == null) _log.LogWarning("Replay far views: GreebleZone.scheduledSpawnIndex not found, a save right after a replay may take plants near you for taken.");
                FieldInfo next = Field(zone, "nextVisible");
                _next = next != null ? FastField.Instance<bool>(next) : null;
                _setNext = FastField.InstanceSetter<bool>(next);
                FieldInfo standsF = Field(data, "GZ");
                PropertyInfo standsP = data != null && standsF == null ? data.GetProperty("GZ", Any) : null;
                if (standsF != null) _zoneOf = FastField.Instance<object>(standsF);
                else if (standsP != null) _zoneOf = delegate(object d) { return standsP.GetValue(d, null); };
                _despawn = zone != null ? zone.GetMethod("Despawn", Any, null, Type.EmptyTypes, null) : null;
                _clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo saves = manager != null ? manager.GetMethod("OnSerializing", Any, null, Type.EmptyTypes, null) : null;
                if (_place == null || _look == null || _all == null || _seed == null || _states == null || _plants == null || _shows == null || _zoneOf == null || _despawn == null || saves == null)
                {
                    Status = "members not found (" + (_place == null ? "PlayerLoc " : "") + (_all == null ? "zones " : "") + (_seed == null || _states == null || _zoneOf == null ? "data " : "") +
                             (_plants == null || _shows == null || _despawn == null ? "zone " : "") + (saves == null ? "OnSerializing" : "") + ")";
                    _log.LogWarning("Replay far views: " + Status + ", far things look as they do from where the watcher stands.");
                    return;
                }
                _harmony = new Harmony(harmonyId + ".farviews");
                const BindingFlags own = BindingFlags.Static | BindingFlags.NonPublic;
                _harmony.Patch(_despawn, null, new HarmonyMethod(typeof(FarViews).GetMethod("Hidden", own)));
                _harmony.Patch(saves, new HarmonyMethod(typeof(FarViews).GetMethod("Filling", own)), new HarmonyMethod(typeof(FarViews).GetMethod("Saving", own)));
                _one = this;
                Status = "hooked";
            }
            catch (Exception e)
            {
                Uninstall();
                Status = e.GetType().Name + ": " + e.Message;
                _log.LogWarning("Replay far views: " + Status + ".");
            }
        }

        public void Uninstall()
        {
            Leave();
            _one = null;
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
        }

        private static FieldInfo Field(Type t, string name)
        {
            for (; t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
                if (f != null) return f;
            }
            return null;
        }

        // --- a replay ----------------------------------------------------------------

        /// Every frame of a replay, once its camera stands: the game looks from there.
        public void Lend(Vector3 camera)
        {
            if (_one != this) return;
            if (!_lent)
            {
                Take();
                GreebleKeeper.Lend();
                _own = _place();
                _restores = ReplayEnemies.Restores;   // here, not at the end: a restore that ends the replay has counted by then
                _lent = true;
            }
            _look(camera);
        }

        /// The replay is over, or a restore begins (before it touches the world): the game looks from the
        /// watcher again, and everything is as it was. Nothing when none was lent.
        public void Return()
        {
            if (!_lent) return;
            _lent = false;
            _look(_own);   // the game's own script goes on from the next frame
            _been.Clear();
            _been.Add(_own);
            _endedAt = Time.frameCount;
            _fillsUntil = Time.time + FillsFor;
            if (GameLoading.Now || PlayerRef.AtTitleScreen || _loan == null)
            {
                GreebleKeeper.Drop();
                Finish();
                return;
            }
            int trees = 0;
            try { trees = GreebleKeeper.Return(); }
            catch (Exception e) { Say(e); }
            _back = 0;
            _looked = false;
            _given.Clear();
            _scenes = SceneCache.SceneEvents;
            _lookAt = 0f;
            Renew();
            for (int i = 0; i < _loan.Count; i++)
            {
                // Each by itself: one that fails must not keep the others from the save.
                try { PutBack(i, false); }
                catch (Exception e) { Say(e); }
            }
            _log.LogInfo("Replay far views: " + _back + " of " + _loan.Count + " plant zone(s) put back as they were, and the sticks around " + trees + " tree(s).");
            _until = Time.time + LookAgain;
        }

        /// Nothing of a replay is kept any longer, for when no Tick will come.
        public void Leave()
        {
            Return();
            Finish();
        }

        // Kept, and the world is still the one it was kept from.
        private bool Fresh { get { return _loan != null && Time.time < _until && ReplayEnemies.Restores == _restores && !GameLoading.Now; } }

        /// Every frame, a replay or not: the second look.
        public void Tick()
        {
            if (_lent || _loan == null) return;
            // From the second frame on they stand where the replay's end put them back, the start's place is not theirs.
            if (Time.frameCount > _endedAt + 1)
            {
                Vector3 at = _place();
                if (_endedAt >= 0) { _been.Clear(); _endedAt = -2; }
                if (_been.Count == 0 || (_been[_been.Count - 1] - at).sqrMagnitude > Step * Step) _been.Add(at);
            }
            if (ReplayEnemies.Restores != _restores || GameLoading.Now || PlayerRef.AtTitleScreen) { if (Time.time >= _until) Finish(); return; }
            ComeIn();
            if (Time.time < _until) return;
            if (!_looked)
            {
                _looked = true;
                _back = 0;
                try
                {
                    for (int i = 0; i < _loan.Count; i++) PutBack(i, true);
                }
                catch (Exception e) { Say(e); }
                if (_back > 0) _log.LogInfo("Replay far views: " + _back + " far plant zone(s) put back on the second look.");
            }
            if (_lookAt == 0f && !Away() || Time.time > _until + ComesBack) Finish();
        }

        // Zones whose scene comes back after the replay's end get their marks soon after it, before the watcher has
        // taken anything there.
        private void ComeIn()
        {
            if (_scenes != SceneCache.SceneEvents)
            {
                _scenes = SceneCache.SceneEvents;
                _lookAt = Time.time + Settles;
            }
            if (_lookAt == 0f || Time.time < _lookAt) return;
            _lookAt = Renew() ? 0f : Time.time + Settles;
            _back = 0;
            for (int i = 0; i < _anew.Count; i++)
            {
                _given.Add(_anew[i]);
                try { PutBack(_anew[i], false); }
                catch (Exception e) { Say(e); }
            }
            if (_back > 0) _log.LogInfo("Replay far views: " + _back + " plant zone(s) put back as they came in again.");
        }

        // Some are still without their scene. One that had its marks back and went again is the game's.
        private bool Away()
        {
            int m = _managers.Count - 1;
            if (m < 0 || _managers[m].Loose == null) return false;
            Zones z = _managers[m];
            for (int i = 0; i < z.Count; i++) if (z.Loose[i] == null && !_given.Contains(z.First + i)) return true;
            return false;
        }

        // The zones outside the managers' lists that were made anew with their scene. False when one is there but not ready.
        private bool Renew()
        {
            _anew.Clear();
            int m = _managers.Count - 1;
            if (m < 0 || _managers[m].Loose == null) return true;
            Zones z = _managers[m];
            bool[] gone = new bool[z.Count];
            int left = 0;
            for (int i = 0; i < z.Count; i++) { gone[i] = z.Loose[i] == null && !_given.Contains(z.First + i); if (gone[i]) left++; }
            if (left == 0) return true;
            bool ready = true;
            try
            {
                UnityEngine.Object[] found = WakeNotes.All(_dataOf.DeclaringType);
                for (int k = 0; k < found.Length && left > 0; k++)
                {
                    Component zone = found[k] as Component;
                    if (zone == null) continue;
                    int i = ZoneLoan.Again(zone.name, zone.transform.position, z.Names, z.Places, gone);
                    if (i < 0) continue;
                    object data = _dataOf.GetValue(zone, null);
                    if (data == null) ready = false;
                    if (data == null || _index.ContainsKey(data)) continue;
                    _index[data] = z.First + i;
                    z.All.SetValue(data, i);
                    z.Loose[i] = zone;
                    gone[i] = false;
                    left--;
                    _anew.Add(z.First + i);
                }
            }
            catch (Exception e) { Say(e); }
            return ready;
        }

        private void Finish()
        {
            _loan = null;
            _managers.Clear();
            _index.Clear();
        }

        private void Take()
        {
            Finish();
            int count = 0;
            UnityEngine.Object[] found = WakeNotes.All(_all.DeclaringType);
            for (int i = 0; i < found.Length; i++)
            {
                Zones z;
                z.Manager = found[i] as Component;
                z.All = _all.GetValue(found[i]) as Array;
                z.First = count;
                z.Count = z.All != null ? z.All.Length : 0;
                z.Loose = null;
                z.Names = null;
                z.Places = null;
                z.Stood = null;
                z.Were = null;
                if (z.Manager == null || z.All == null) continue;
                _managers.Add(z);
                count += z.Count;
            }
            for (int m = 0; m < _managers.Count; m++)
                for (int i = 0; i < _managers[m].Count; i++)
                {
                    object data = _managers[m].All.GetValue(i);
                    if (data != null) _index[data] = _managers[m].First + i;
                }
            count += TakeLoose(count);
            ZoneLoan loan = new ZoneLoan(count);
            for (int m = 0; m < _managers.Count; m++)
                for (int i = 0; i < _managers[m].Count; i++)
                {
                    object data = _managers[m].All.GetValue(i);
                    if (data == null) continue;
                    int at = _managers[m].First + i;
                    Component zone = ZoneOf(m, i, data);
                    bool shows = zone != null && _shows(zone);
                    loan.Take(at, shows, _seed(data), shows ? null : StatesOf(data), shows ? null : PlantsOf(zone));
                }
            _loan = loan;
        }

        // Those in no manager's list. The ones on pooled trees are Game/GreebleKeeper's. How many.
        private int TakeLoose(int first)
        {
            UnityEngine.Object[] found = WakeNotes.All(_dataOf.DeclaringType);
            List<object> marks = new List<object>();
            List<Component> zones = new List<Component>();
            for (int i = 0; i < found.Length; i++)
            {
                Component zone = found[i] as Component;
                object data = null;
                // Each by itself: one that fails must not keep the others, or the whole replay, from going on.
                try { if (zone != null) data = _dataOf.GetValue(zone, null); }
                catch (Exception e) { Say(e); }
                if (data == null || _index.ContainsKey(data) || zone.transform.root.name == "Pooling") continue;
                _index[data] = first + marks.Count;
                marks.Add(data);
                zones.Add(zone);
            }
            if (marks.Count == 0) return 0;
            Zones z = new Zones();
            z.All = marks.ToArray();
            z.Loose = zones.ToArray();
            z.Names = new string[zones.Count];
            z.Places = new Vector3[zones.Count];
            z.Stood = new bool[zones.Count][];
            z.Were = new byte[zones.Count][];
            for (int i = 0; i < zones.Count; i++)
            {
                z.Names[i] = zones[i].name;
                z.Places[i] = zones[i].transform.position;
                if (!_shows(zones[i])) continue;
                z.Stood[i] = Standing(zones[i]);
                z.Were[i] = StatesOf(marks[i]);
            }
            z.First = first;
            z.Count = marks.Count;
            _managers.Add(z);
            return z.Count;
        }

        private bool[] Standing(Component zone)
        {
            GameObject[] all = _things != null ? _things.GetValue(zone) as GameObject[] : null;
            if (all == null) return null;
            bool[] stand = new bool[all.Length];
            for (int i = 0; i < all.Length; i++) stand[i] = all[i] != null && all[i].activeSelf;
            return stand;
        }

        // One outside the lists was in sight and is hidden for the first time. The watcher takes nothing during a replay:
        // a thing that stood at its start and reads as taken went with its scene (seen in caves, PC 2026-12-31).
        private void ReadLoose(int at, object data, Component zone)
        {
            Zones z = _managers[_managers.Count - 1];
            byte[] states = StatesOf(data);
            int mended = z.Loose != null && at >= z.First ? ZoneLoan.Restand(states, z.Were[at - z.First], z.Stood[at - z.First]) : 0;
            _loan.Read(at, _seed(data), states, mended > 0 ? null : PlantsOf(zone));   // null: made anew from the marks
        }

        // --- one zone -------------------------------------------------------------------

        // Its data names it by its number in the list, which the ones outside it don't have.
        private Component ZoneOf(int m, int i, object data)
        {
            Component[] loose = _managers[m].Loose;
            return loose != null ? loose[i] : _zoneOf(data) as Component;
        }

        private object DataAt(int at, out Component zone)
        {
            zone = null;
            for (int m = _managers.Count - 1; m >= 0; m--)
            {
                if (at < _managers[m].First) continue;
                Array all = Now(m);
                object data = all != null ? all.GetValue(at - _managers[m].First) : null;
                if (data != null) zone = ZoneOf(m, at - _managers[m].First, data);
                return data;
            }
            return null;
        }

        // Its zones as the game has them now: a scene that went and came back may have made them anew, in the
        // same order (a save knows them by it). Null when they are others.
        private Array Now(int m)
        {
            Zones z = _managers[m];
            if (z.Loose != null) return z.All;
            if (z.Manager == null) return null;
            Array all = _all.GetValue(z.Manager) as Array;
            if (all == null || all.Length != z.Count) return null;
            if (ReferenceEquals(all, z.All)) return all;
            z.All = all;
            _managers[m] = z;
            for (int i = 0; i < all.Length; i++)
            {
                object data = all.GetValue(i);
                if (data != null) _index[data] = z.First + i;
            }
            return all;
        }

        private byte[] StatesOf(object data)
        {
            byte[] all = _states(data);
            return all != null ? (byte[])all.Clone() : null;
        }

        // The zone's own list, with when a plant that grows again was taken: the save has no such time.
        private object PlantsOf(Component zone) { return zone != null ? Copy(_plants.GetValue(zone) as Array) : null; }

        private Array Copy(Array of)
        {
            if (of == null) return null;
            Array all = (Array)of.Clone();
            if (of.GetType().GetElementType().IsValueType) return all;
            for (int i = 0; i < all.Length; i++)
            {
                object one = all.GetValue(i);
                if (one != null) all.SetValue(_clone.Invoke(one, null), i);
            }
            return all;
        }

        // From every place the watcher was at since the replay's end.
        private bool IsFar(Component zone, float than)
        {
            if (zone == null) return false;
            Vector3 p = zone.transform.position;
            for (int i = 0; i < _been.Count; i++) if ((p - _been[i]).sqrMagnitude <= than * than) return false;
            return true;
        }

        // One that shows goes too; the game shows it again where the watcher is near.
        private void PutBack(int at, bool second)
        {
            Component zone;
            object data = DataAt(at, out zone);
            if (data == null) return;
            bool shows = zone != null && _shows(zone), wakes = zone != null && !shows && _next != null && _next(zone);
            if (second && !IsFar(zone, FarOff)) return;
            bool hide = (shows || wakes) && IsFar(zone, NotAsked);
            if (_loan.Unread(at))
            {
                // In view all the time, as by a start the watcher has left again: what it writes as it hides is what they took there.
                if (second && hide) Hide(zone, shows);
                return;
            }
            bool changed = _loan.Returns(at, _seed(data), _states(data));
            if (!changed && !hide) return;
            if (changed) _back++;
            if (zone != null)
            {
                Hide(zone, shows);
                _plants.SetValue(zone, Copy(_loan.Plants(at) as Array));   // null: made anew from the bytes as it shows
            }
            _setSeed(data, _loan.Seed(at));
            _setStates(data, _loan.States(at));
        }

        private void Hide(Component zone, bool shows)
        {
            _despawn.Invoke(zone, null);
            if (shows) _setShows(zone, false);
            if (_setNext != null) _setNext(zone, false);
        }

        // --- the game's own moments --------------------------------------------------------

        // A zone was hidden: what was taken from it is written down now.
        private static void Hidden(object __instance)
        {
            FarViews f = _one;
            if (f == null || !f._lent || f._loan == null) return;
            try
            {
                object data = f._dataOf.GetValue(__instance, null);
                int at;
                if (data == null || !f._index.TryGetValue(data, out at)) { GreebleKeeper.Hidden(__instance as Component); return; }
                if (f._loan.Unread(at)) f.ReadLoose(at, data, __instance as Component);
            }
            catch (Exception e) { f.Say(e); }
        }

        // A save begins: the marks of each zone that is still putting up its plants.
        private static void Filling(object __instance)
        {
            FarViews f = _one;
            if (f == null) return;
            f._filling.Clear();
            f._filled.Clear();
            f._filledTo.Clear();
            if (f._nextUp == null || !f._lent && Time.time >= f._fillsUntil) return;
            try
            {
                Array all = f._all.GetValue(__instance) as Array;
                for (int i = 0; all != null && i < all.Length; i++)
                {
                    object data = all.GetValue(i);
                    Component zone = data != null ? f._zoneOf(data) as Component : null;
                    if (zone == null || !f._shows(zone)) continue;
                    byte[] marks = f._states(data);
                    int next = f._nextUp(zone);
                    if (marks == null || next >= marks.Length) continue;
                    f._filling.Add(data);
                    f._filled.Add((byte[])marks.Clone());
                    f._filledTo.Add(next);
                }
            }
            catch (Exception e) { f.Say(e); }
        }

        // What the game has marked as taken only because it doesn't stand yet.
        private void Unmark()
        {
            int plants = 0;
            for (int i = 0; i < _filling.Count; i++) plants += ZoneLoan.Unmark(_states(_filling[i]), _filled[i], _filledTo[i]);
            if (plants > 0) _log.LogInfo("Replay far views: " + plants + " plant(s) not up yet kept from being saved as taken.");
            _filling.Clear();
            _filled.Clear();
            _filledTo.Clear();
        }

        // The game has written its zones' marks for a save: what a replay changed is no part of it.
        private static void Saving(object __instance)
        {
            FarViews f = _one;
            if (f != null)
            {
                try { f.Unmark(); }
                catch (Exception e) { f.Say(e); }
            }
            if (f == null || f._loan == null || !f._lent && !f.Fresh) return;
            try
            {
                int set = 0;
                for (int m = 0; m < f._managers.Count; m++)
                {
                    Array all = ReferenceEquals(f._managers[m].Manager, __instance) ? f.Now(m) : null;
                    for (int i = 0; all != null && i < all.Length; i++)
                    {
                        object data = all.GetValue(i);
                        int at = f._managers[m].First + i;
                        if (data == null) continue;
                        // After the replay, until the second look: the far ones alone, near ones are the watcher's again.
                        if (!f._lent && (f._loan.Unread(at) || !f.IsFar(f._zoneOf(data) as Component, FarOff))) continue;
                        // In view since the replay began: these marks are what was taken before it.
                        if (f._loan.Unread(at)) f._loan.Read(at, f._seed(data), f.StatesOf(data), null);   // its own list doesn't know them yet: made anew
                        if (!f._loan.Writes(at, f._seed(data), f._states(data))) continue;
                        f._setSeed(data, f._loan.Seed(at));
                        f._setStates(data, f._loan.States(at));
                        set++;
                    }
                }
                f._log.LogInfo("Replay far views: a save during or right after a replay, " + set + " plant zone(s) written as they were before it.");
            }
            catch (Exception e) { f.Say(e); }
        }

        private bool _said;

        private void Say(Exception e)
        {
            if (_said) return;
            _said = true;
            if (e.InnerException != null) e = e.InnerException;
            _log.LogWarning("Replay far views: plant zones not all kept, " + e.GetType().Name + ": " + e.Message);
        }
    }
}
