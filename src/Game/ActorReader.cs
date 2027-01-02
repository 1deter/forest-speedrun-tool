using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Reads the cannibals near the player, the endgame boss and the
    // animals near the player (T-1151, the section *animals* below; fish and
    // sharks in slots of their own, T-1255; birds and geese, T-1258) for the run
    // recorder (T-1074; Data/ActorTrack, docs/decisions.md *Replays:
    // enemies, animals, the boss and breakables*). Read-only: nothing on a
    // cannibal is set, sent or called - a live run's enemies behave as
    // they would without it.
    //
    // WHO (all confirmed earlier; Game/EnemyKeeper, Game/BossHold):
    //   Scene.MutantControler.activeCannibals and .activeBabies (the
    //   boss's babies, prefab mutant_baby: PC 2026-12-22) - the live roots;
    //   mutantTypeSetup (on the root) .health -> EnemyHealth.Health;
    //   Scene.SceneTracker.EndgameBoss - the boss, set a few seconds after
    //   the endgame loads. It is her child `girl_base` (game-notes *Megan
    //   needs ~7 s after a load*), so her mutantTypeSetup is looked for on
    //   it, then up, then down. She is one object from the seat to her
    //   death, and her look changes on the way (scale 1 seated, 1.25 in
    //   the fight, the toy hidden).
    // Everything else is Unity's own API on what those give: the first
    // Animator under the root (its layers, its float parameters, its
    // speed), the root for the place and the animator's object for the
    // yaw (PC 2026-12-22, game-notes *A cannibal as a replay sees it*: the
    // root's yaw stays 0; an animal's facing is on its animator object
    // too), the renderers for the look. Every followed actor's look is
    // read again at each 5 Hz pass (T-1150): a far cannibal has no
    // renderer on, then its far model, then the full one, and a burning
    // one changes skin. The time of that pass with a camp near is not
    // measured yet (limit 0.3 ms a frame; if over, spread it over passes).
    //
    // WHEN: who is followed is decided 5 times a second - in at InRange
    // from the player, out at OutRange, the MaxLive nearest, the boss
    // within BossIn / BossOut (her object exists while the runner is on
    // the surface, far from her: PC 2026-12-22, a surface run followed
    // her); one that is destroyed or switched off (a pooled
    // despawn) is let go after its last health went over once more. A
    // followed actor's layers and health are read every frame, the rest
    // on the recorder's 30 Hz tick.
    // No allocation on a frame where nobody appears and no look changes (a
    // new actor costs its sample's buffers; a look its string, a material
    // its name, once each).
    // ------------------------------------------------------------------
    public sealed class ActorReader
    {
        public const int MaxLive = 16;
        public const float InRange = 60f;
        public const float OutRange = 75f;
        /// The boss: wider than her room, far less than the way down to it.
        public const float BossIn = 150f;
        public const float BossOut = 200f;
        /// Animals have their own slots, after the boss's, and a shorter reach.
        public const int MaxAnimals = 8;
        public const float AnimalIn = 40f;
        public const float AnimalOut = 50f;
        private const int FirstAnimal = MaxLive + 1;
        /// Fish and sharks have slots of their own again (T-1255): a pond
        /// holds ten fish, which would take every land animal's slot.
        public const int MaxWater = 8;
        private const int FirstWater = FirstAnimal + MaxAnimals;
        /// Birds and geese (T-1258), their own slots too: up to 16 birds
        /// and 11 geese (counted at one lake) exist. 8 slots left three of
        /// those out of the replay (T-2644).
        public const int MaxAir = 16;
        /// Not more of them taken up in one pass than before: taking one up
        /// is the dear part.
        private const int AirAtOnce = 8;
        private const int FirstAir = FirstWater + MaxWater;
        private const int MembershipEvery = 6;   // full (30 Hz) ticks: 5 Hz
        private const int MaxRenderers = 400;

        private sealed class Slot
        {
            public bool Used;
            public bool Boss;
            public bool Animal;
            public GameObject Go;
            public Animator An;
            public Transform Root;      // carries the place
            public Transform At;        // the animator's transform (carries the yaw), else the root
            public Renderer[] Renderers;
            public string[] Keys;       // its renderers' names as the look writes them (made once)
            public int[] Floats;        // the float parameters' hashes
            public object Health;       // the EnemyHealth, or null
            public Component[] Fires;   // its fire markers' spawners (ActorFire), or null
            public GameObject[] FireSeen, FireSpent;   // a marker's flame that showed, and the one that ran out
            public bool Last;           // switched off: its last reading was handed over
            public readonly ActorSample S = new ActorSample();
        }

        private sealed class Shape
        {
            public string[] Names;
            public int[] Hashes;
        }

        private readonly ManualLogSource _log;
        private readonly Slot[] _slots = new Slot[MaxLive + 1 + MaxAnimals + MaxWater + MaxAir];   // cannibals, the boss's, the land animals', the fish's and sharks', the birds' and geese's
        private readonly ActorSample[] _out = new ActorSample[MaxLive + 1 + MaxAnimals + MaxWater + MaxAir];
        private readonly GameObject[] _cand = new GameObject[64];
        private readonly float[] _candD = new float[64];
        private readonly bool[] _candShark = new bool[64];
        // An animator's float parameters, by its controller: read once.
        private readonly Dictionary<int, Shape> _shapes = new Dictionary<int, Shape>();
        private readonly StringBuilder _sb = new StringBuilder(128);
        private int _fullTicks;

        private bool _bound;
        private Func<object> _controller;          // static Scene.MutantControler
        private Func<object, object> _active;      // mutantController.activeCannibals
        private Func<object, object> _babies;      // mutantController.activeBabies
        // Actors that threw while read (instance ids): not taken again, so
        // one broken body cannot be opened as a new actor 5 times a second.
        private readonly HashSet<int> _bad = new HashSet<int>();
        private bool _saidBad;
        private Func<object> _tracker;             // static Scene.SceneTracker
        private Func<object, object> _boss;        // sceneTracker.EndgameBoss
        private Type _typeSetup;                   // mutantTypeSetup
        private Func<object, object> _health;      // mutantTypeSetup.health
        private Func<object, int> _healthValue;    // EnemyHealth.Health

        public string Status { get; private set; }

        /// Actors followed now.
        public int Following
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _slots.Length; i++) if (_slots[i].Used) n++;
                return n;
            }
        }

        public ActorReader(ManualLogSource log)
        {
            _log = log;
            Last = this;
            Status = "not bound";
            for (int i = 0; i < _slots.Length; i++) _slots[i] = new Slot();
        }

        private void Bind()
        {
            _bound = true;
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            try
            {
                Type scene = GameBridge.FindGameType("TheForest.Utils.Scene");
                Type ctrl = GameBridge.FindGameType("mutantController");
                Type tracker = GameBridge.FindGameType("sceneTracker");
                Type health = GameBridge.FindGameType("EnemyHealth");
                _typeSetup = GameBridge.FindGameType("mutantTypeSetup");
                if (scene != null)
                {
                    _controller = FastField.Static<object>(scene.GetField("MutantControler", stat));
                    _tracker = FastField.Static<object>(scene.GetField("SceneTracker", stat));
                }
                if (ctrl != null)
                {
                    _active = FastField.Instance<object>(ctrl.GetField("activeCannibals", inst));
                    _babies = FastField.Instance<object>(ctrl.GetField("activeBabies", inst));
                }
                if (tracker != null) _boss = FastField.Instance<object>(tracker.GetField("EndgameBoss", inst));
                if (_typeSetup != null) _health = FastField.Instance<object>(_typeSetup.GetField("health", inst));
                if (health != null)
                {
                    FieldInfo hv = health.GetField("Health", inst);
                    if (hv != null && hv.FieldType == typeof(int)) _healthValue = FastField.Instance<int>(hv);
                }
            }
            catch (Exception e)
            {
                Status = "error: " + e.Message;
                if (_log != null) _log.LogWarning("Replay actors: " + Status + ".");
                return;
            }
            Status = "cannibals:" + (_controller != null && _active != null) + " babies:" + (_controller != null && _babies != null) + " boss:" + (_tracker != null && _boss != null) +
                     " health:" + (_typeSetup != null && _health != null && _healthValue != null);
            if (_log != null) _log.LogInfo("Replay actors: reading " + Status + ".");
        }

        /// Nobody is followed any more (a run ended, a level unloaded).
        public void Reset()
        {
            for (int i = 0; i < _slots.Length; i++) Release(_slots[i]);
            _bad.Clear();
            _fullTicks = 0;
        }

        /// The recorder's ActorSource. Never throws into the run.
        public int Read(Vector3 player, bool full, out ActorSample[] samples)
        {
            samples = _out;
            try
            {
                if (!_bound) Bind();
                if (full && _fullTicks++ % MembershipEvery == 0) Membership(player);

                int n = 0;
                float pace = Time.timeScale;
                for (int i = 0; i < _slots.Length; i++)
                {
                    Slot s = _slots[i];
                    if (!s.Used) continue;
                    try
                    {
                        // Destroyed (the boss, 0.04 s after her animator goes
                        // off) or switched off (a kill despawns a cannibal):
                        // its health - read every frame, so the last one
                        // before it went is in hand - goes over once more
                        // on a position tick, so a death is kept as one.
                        if (s.Go == null || s.At == null || s.Root == null || !s.Go.activeInHierarchy)
                        {
                            if (s.Last) { Release(s); continue; }
                            if (!full) continue;
                            s.Last = true;
                            ReadHealth(s);
                            Still(s.S.Anim);
                            _out[n++] = s.S;
                            continue;
                        }
                        s.Last = false;
                        ReadHealth(s);
                        ReadLayers(s, pace);
                        if (full)
                        {
                            // An animator that is off keeps its last floats (as its layers).
                            if (s.An != null && s.Floats != null && s.An.isActiveAndEnabled && s.An.isInitialized)
                                for (int f = 0; f < s.Floats.Length; f++) s.S.Anim.Floats[f] = s.An.GetFloat(s.Floats[f]);
                            s.S.Anim.Yaw = s.At.eulerAngles.y;
                            s.S.P = s.Root.position;
                            if (s.An != null) s.S.Speed = s.An.speed;
                        }
                        _out[n++] = s.S;
                    }
                    catch (Exception e) { Bad(s, e); }   // this one only: the others are still read
                }
                return n;
            }
            catch (Exception e)
            {
                if (!_saidBad && _log != null) _log.LogWarning("Replay actors: a reading failed, nobody recorded this frame: " + e.Message);
                _saidBad = true;
                return 0;
            }
        }

        // An actor that threw is let go and never taken again this run;
        // said once a session.
        private void Bad(Slot s, Exception e)
        {
            try { _bad.Add(s.S.Key); } catch (Exception) { }
            Release(s);
            if (_saidBad || _log == null) return;
            _saidBad = true;
            _log.LogWarning("Replay actors: an actor could not be read and is left out: " + e.Message);
        }

        // As Game/AnimReader reads the player's (that file is the practice
        // file's; this one ships in the run file): the state, its
        // normalized time and its rate per second of run time, the weight,
        // and in a crossfade the next state and the progress.
        private static void ReadLayers(Slot s, float timeScale)
        {
            AnimSnapshot a = s.S.Anim;
            Animator an = s.An;
            if (a.Layers <= 0) return;
            // An animator that is off (a ragdoll, a body lying dead) must
            // not be asked - Unity logs a warning per call. It holds its
            // last state, at rate 0.
            if (an == null || !an.isActiveAndEnabled || !an.isInitialized) { Still(a); return; }
            for (int i = 0; i < a.Layers; i++)
            {
                AnimatorStateInfo st = an.GetCurrentAnimatorStateInfo(i);
                a.Hash[i] = st.fullPathHash;
                a.Time[i] = st.normalizedTime;
                a.Rate[i] = AnimSnapshot.RateOf(st.length, timeScale);
                a.Weight[i] = i == 0 ? 1f : an.GetLayerWeight(i);
                if (an.IsInTransition(i))
                {
                    AnimatorStateInfo nx = an.GetNextAnimatorStateInfo(i);
                    a.Next[i] = nx.fullPathHash;
                    a.NextTime[i] = nx.normalizedTime;
                    a.NextRate[i] = AnimSnapshot.RateOf(nx.length, timeScale);
                    a.P[i] = an.GetAnimatorTransitionInfo(i).normalizedTime;
                }
                else a.Next[i] = 0;
            }
        }

        private static void Still(AnimSnapshot a)
        {
            for (int i = 0; i < a.Layers; i++) { a.Rate[i] = 0f; a.NextRate[i] = 0f; }
        }

        // Who is followed: 5 times a second.
        private void Membership(Vector3 player)
        {
            float outSq = OutRange * OutRange, inSq = InRange * InRange;
            for (int i = 0; i < MaxLive; i++)
            {
                Slot s = _slots[i];
                if (!s.Used) continue;
                // Destroyed or switched off: Read hands over its last reading, then lets it go.
                if (s.Go == null || s.At == null || s.Root == null || !s.Go.activeInHierarchy) continue;
                if ((s.Root.position - player).sqrMagnitude > outSq) { Release(s); continue; }
                // Every pass, not once: the far model gives way to the full one as it
                // comes near, and a burning one's skin changes (PC 2026-12-22).
                Look(s);
            }
            Slot bossSlot = _slots[MaxLive];
            if (bossSlot.Used && bossSlot.Go != null && bossSlot.At != null && bossSlot.Root != null &&
                (bossSlot.Root.position - player).sqrMagnitude > BossOut * BossOut) Release(bossSlot);
            if (bossSlot.Used && bossSlot.Go != null && bossSlot.At != null) Look(bossSlot);   // hers changes over the fight

            GameObject boss = Boss();
            // Another boss object than the one followed: the old one's last
            // reading first (Read), then this one at a later pass.
            if (bossSlot.Used && bossSlot.Go != null && boss != null && !ReferenceEquals(bossSlot.Go, boss)) Release(bossSlot);
            if (!bossSlot.Used && boss != null && boss.activeInHierarchy && !_bad.Contains(boss.GetInstanceID()) && Ready(boss) &&
                (boss.transform.position - player).sqrMagnitude <= BossIn * BossIn)
                TryTake(bossSlot, boss, true, false);

            Animals(player);

            int free = 0;
            for (int i = 0; i < MaxLive; i++) if (!_slots[i].Used) free++;
            if (free == 0) return;

            object ctrl = _controller != null ? _controller() : null;
            if ((ctrl as UnityEngine.Object) == null) return;
            int cands = 0;
            cands = Candidates(_active != null ? _active(ctrl) as IList : null, player, inSq, cands);
            cands = Candidates(_babies != null ? _babies(ctrl) as IList : null, player, inSq, cands);
            // The nearest first, into the free slots.
            for (int slot = 0; slot < MaxLive && cands > 0; slot++)
            {
                if (_slots[slot].Used) continue;
                int best = 0;
                for (int c = 1; c < cands; c++) if (_candD[c] < _candD[best]) best = c;
                TryTake(_slots[slot], _cand[best], false, false);
                cands--;
                _cand[best] = _cand[cands];
                _candD[best] = _candD[cands];
            }
            for (int c = 0; c < _cand.Length; c++) _cand[c] = null;
        }

        // --- animals ---------------------------------------------------------
        // PC 2026-12-22 (game-notes *Animals as a replay sees them*): every
        // live animal is in PoolManager.Pools["creatures"]._spawned, a list
        // of Transforms (the sceneTracker lists miss lizard, turtle, tortoise
        // and crocodile). Fish and sharks are in that pool too (WaterKinds
        // below, slots of their own), and other "...Go" prefabs exist (a
        // goose, a worm): only the kinds read on the PC are taken. Health is not read
        // (animalHealth.Health exists): a kill switches the animal off in
        // that frame with a ragdoll in its place and health reads full
        // again, so a track ends with `gone` and health would add nothing.

        private static readonly string[] AnimalKinds =
            { "deerGo", "boarGo", "rabbitGo", "raccoonGo", "squirrelGo", "lizardGo", "tortoiseGo", "turtleGo", "crocodileGo" };

        // Fish and sharks (PC tester-2 2026-12-22, game-notes *Fish and sharks as
        // a replay sees them*): in the same pool, the root moves and holds the
        // Animator. A live one reads "fish_large(Clone)005".
        private static readonly string[] WaterKinds = { "fish_small", "fish_medium", "fish_large", "shark_base" };

        // 1 a land animal, 2 a fish, 3 a shark (the water class is 2 and 3), 0 neither.
        private static int CreatureKind(string prefab)
        {
            for (int i = 0; i < AnimalKinds.Length; i++) if (AnimalKinds[i] == prefab) return 1;
            for (int i = 0; i < WaterKinds.Length; i++)
                if (string.Equals(WaterKinds[i], prefab, StringComparison.OrdinalIgnoreCase)) return i == WaterKinds.Length - 1 ? 3 : 2;
            return 0;
        }

        private static bool OfClass(int kind, int wanted)
        {
            return wanted == 2 ? kind == 2 || kind == 3 : kind == wanted;
        }

        private FieldInfo _poolsField, _poolsDict, _spawnedField;
        private PropertyInfo _poolsProp;
        private bool _poolsBound;
        private object _creatures;
        private readonly Dictionary<int, int> _kindOf = new Dictionary<int, int>();   // instance id -> CreatureKind

        private IList Creatures()
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            if (!_poolsBound)
            {
                _poolsBound = true;
                Type pm = GameBridge.FindGameType("PathologicalGames.PoolManager");
                // A field or a property, whichever the type has.
                _poolsField = pm != null ? pm.GetField("Pools", any) : null;
                _poolsProp = pm != null && _poolsField == null ? pm.GetProperty("Pools", any) : null;
                Type dict = _poolsField != null ? _poolsField.FieldType : _poolsProp != null ? _poolsProp.PropertyType : null;
                if (dict != null) _poolsDict = dict.GetField("_pools", any);
                if (_log != null) _log.LogInfo("Replay actors: reading animals:" + (_poolsDict != null) + ".");
            }
            if (_poolsDict == null) return null;
            if ((_creatures as UnityEngine.Object) == null)
            {
                _creatures = null;
                _kindOf.Clear();
                object all = _poolsField != null ? _poolsField.GetValue(null) : _poolsProp.GetValue(null, null);
                IDictionary pools = all != null ? _poolsDict.GetValue(all) as IDictionary : null;
                if (pools == null || !pools.Contains("creatures")) return null;
                _creatures = pools["creatures"];
                if ((_creatures as UnityEngine.Object) == null) { _creatures = null; return null; }
                _spawnedField = _creatures.GetType().GetField("_spawned", any);
            }
            return _spawnedField != null ? _spawnedField.GetValue(_creatures) as IList : null;
        }

        private void Animals(Vector3 player)
        {
            Creatures(player, FirstAnimal, FirstWater, 1);
            Creatures(player, FirstWater, FirstAir, 2);
            Air(player);
        }

        // --- birds and geese -------------------------------------------------
        // Neither is in a pool (IL + PC tester-2 2026-12-22, game-notes *Birds
        // and geese as a replay sees them*). Birds: sceneTracker.birdController
        // .myBirds, a fixed GameObject[] made once; alive = switched on (a dead
        // or far one is put at 0,0,0 and off, and flies again later). Geese:
        // gooseController.spawnedGeese of each controller in the scene,
        // instantiated and destroyed. The root moves for both; a goose's
        // Animator is on a child that stays at local 0.
        private Func<object, object> _birdCtrl, _myBirds, _geese;
        private Type _gooseCtrlType;
        private UnityEngine.Object[] _gooseCtrls;
        private int _gooseScenes = -1;   // _levelLoads at the search: a level loaded since = search again
        // Levels loaded this launch: whole-scene loads only (LoadSceneMode.Single). The
        // streamed scenes at a cave door load additively, 2 loads and 2 unloads each way, and
        // must not search (15-25 ms each, in an official run too). Static and never taken
        // off: it only counts.
        private static int _levelLoads;
        private static bool _sceneHooked;
        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m)
        {
            if (m == UnityEngine.SceneManagement.LoadSceneMode.Single) _levelLoads++;
        }
        private bool _airBound;

        private void BindAir()
        {
            if (_airBound) return;
            // Its own try: a birds member missing must not take the geese with it.
            _airBound = true;
            try
            {
                const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                Type tracker = GameBridge.FindGameType("sceneTracker");
                Type birds = GameBridge.FindGameType("lb_BirdController");
                _gooseCtrlType = GameBridge.FindGameType("gooseController");
                FieldInfo bc = tracker != null ? tracker.GetField("birdController", inst) : null;
                FieldInfo mb = birds != null ? birds.GetField("myBirds", inst) : null;
                FieldInfo sg = _gooseCtrlType != null ? _gooseCtrlType.GetField("spawnedGeese", inst) : null;
                if (bc != null) _birdCtrl = FastField.Instance<object>(bc);
                if (mb != null) _myBirds = FastField.Instance<object>(mb);
                if (sg != null) _geese = FastField.Instance<object>(sg);
                if (_log != null) _log.LogInfo("Replay actors: reading birds:" + (_birdCtrl != null && _myBirds != null) + " geese:" + (_geese != null) + ".");
            }
            catch (Exception e)
            {
                if (_log != null) _log.LogWarning("Replay actors: birds and geese could not be bound: " + e.Message);
            }
        }

        /// The birds' controller and the flocks', without a search but the one a level: for a replay's copies (T-2630).
        public void AirControllers(out object birds, out UnityEngine.Object[] geese)
        {
            if (!_bound) Bind();
            BindAir();
            object t = _tracker != null ? _tracker() : null;
            birds = (t as UnityEngine.Object) != null && _birdCtrl != null ? _birdCtrl(t) : null;
            geese = null;
            if (_gooseCtrlType == null) return;
            HookScenes();
            FindGeese();
            geese = _gooseCtrls;
        }

        private void HookScenes()
        {
            if (_sceneHooked) return;
            _sceneHooked = true;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void FindGeese()
        {
            int scenes = _levelLoads;
            if (_gooseCtrls != null && scenes == _gooseScenes) return;
            _gooseScenes = scenes;
            _gooseCtrls = UnityEngine.Object.FindObjectsOfType(_gooseCtrlType);
            if (_log != null) _log.LogInfo("Replay actors: " + _gooseCtrls.Length + " goose flock(s) found in this level.");
        }

        /// The last reader made (the run timer's), for a replay that hides the watcher's own animals.
        public static ActorReader Last;

        /// Every live animal the game has out now, of the kinds a run records: land animals,
        /// fish and sharks (the creatures pool), birds, geese. For Game/ReplayAnimals, twice a
        /// second during a replay, never while recording. Each source by itself: one that
        /// cannot be read leaves the others.
        public void LiveAnimals(List<GameObject> into)
        {
            if (!_bound) Bind();   // a session that only watches never recorded
            try
            {
                IList spawned = Creatures();
                for (int i = 0; spawned != null && i < spawned.Count; i++)
                {
                    Transform t = spawned[i] as Transform;
                    if (t == null || !t.gameObject.activeInHierarchy) continue;
                    int id = t.gameObject.GetInstanceID(), kind;
                    if (!_kindOf.TryGetValue(id, out kind))
                    {
                        kind = CreatureKind(PrefabName(t.gameObject.name));
                        if (_kindOf.Count > 4000) _kindOf.Clear();
                        _kindOf[id] = kind;
                    }
                    if (kind != 0) into.Add(t.gameObject);
                }
            }
            catch (Exception e) { LiveFailed("land animals and fish", e); }
            BindAir();
            try
            {
                object t = _tracker != null ? _tracker() : null;
                object ctrl = (t as UnityEngine.Object) != null && _birdCtrl != null && _myBirds != null ? _birdCtrl(t) : null;
                IList birds = (ctrl as UnityEngine.Object) != null ? _myBirds(ctrl) as IList : null;
                for (int i = 0; birds != null && i < birds.Count; i++)
                {
                    GameObject go = birds[i] as GameObject;
                    if (go != null && go.activeInHierarchy) into.Add(go);
                }
            }
            catch (Exception e) { LiveFailed("birds", e); }
            try
            {
                if (_geese == null) return;
                HookScenes();
                FindGeese();
                for (int i = 0; i < _gooseCtrls.Length; i++)
                {
                    IList geese = _gooseCtrls[i] != null ? _geese(_gooseCtrls[i]) as IList : null;
                    for (int k = 0; geese != null && k < geese.Count; k++)
                    {
                        GameObject go = geese[k] as GameObject;
                        if (go != null && go.activeInHierarchy) into.Add(go);
                    }
                }
            }
            catch (Exception e) { LiveFailed("geese", e); }
        }

        private int _liveSaid;

        // Once a kind and a session: what a replay could not hide.
        private void LiveFailed(string what, Exception e)
        {
            int bit = what == "birds" ? 2 : what == "geese" ? 4 : 1;
            if ((_liveSaid & bit) != 0) return;
            _liveSaid |= bit;
            if (_log != null) _log.LogWarning("Replay actors: the live " + what + " could not be listed, a replay leaves them drawn: " + e.GetType().Name + ": " + e.Message);
        }

        private void Air(Vector3 player)
        {
            float outSq = AnimalOut * AnimalOut, inSq = AnimalIn * AnimalIn;
            int free = 0;
            for (int i = FirstAir; i < _slots.Length; i++)
            {
                Slot s = _slots[i];
                if (!s.Used) { free++; continue; }
                if (s.Go == null || s.At == null || s.Root == null || !s.Go.activeInHierarchy) continue;   // Read lets it go
                if ((s.Root.position - player).sqrMagnitude > outSq) { Release(s); free++; continue; }
                Look(s);
            }
            if (free == 0) return;
            int cands = 0;
            BindAir();
            try
            {
                object t = _tracker != null ? _tracker() : null;
                if ((t as UnityEngine.Object) != null && _birdCtrl != null && _myBirds != null)
                {
                    object ctrl = _birdCtrl(t);
                    if ((ctrl as UnityEngine.Object) != null) cands = Candidates(_myBirds(ctrl) as IList, player, inSq, cands);
                }
            }
            catch (Exception e)
            {
                _birdCtrl = null;   // not asked again this session
                if (_log != null) _log.LogWarning("Replay actors: birds could not be read, none is recorded: " + e.Message);
            }
            try
            {
                if (_geese != null)
                {
                    // The flocks' controllers are scene objects with no list of their own. A
                    // search of the scene costs 15-25 ms in this game even when it finds
                    // nothing (gotcha 11): once, and again only after a whole level loaded
                    // (counted by the scene event, so also between runs, when this reader
                    // is not asked), never on a timer. None found = no geese until then.
                    HookScenes();
                    FindGeese();
                    for (int i = 0; i < _gooseCtrls.Length; i++)
                        if (_gooseCtrls[i] != null) cands = Candidates(_geese(_gooseCtrls[i]) as IList, player, inSq, cands);
                }
            }
            catch (Exception e)
            {
                _geese = null;   // not asked again this session
                if (_log != null) _log.LogWarning("Replay actors: geese could not be read, none is recorded: " + e.Message);
            }
            int taken = 0;
            for (int slot = FirstAir; slot < _slots.Length && cands > 0 && taken < AirAtOnce; slot++)
            {
                if (_slots[slot].Used) continue;
                taken++;
                int best = 0;
                for (int c = 1; c < cands; c++) if (_candD[c] < _candD[best]) best = c;
                TryTake(_slots[slot], _cand[best], false, true);
                cands--;
                _cand[best] = _cand[cands];
                _candD[best] = _candD[cands];
            }
            for (int c = 0; c < _cand.Length; c++) _cand[c] = null;
        }

        // One class of creature (CreatureKind) into its own slots [first, end).
        private void Creatures(Vector3 player, int first, int end, int wanted)
        {
            float outSq = AnimalOut * AnimalOut, inSq = AnimalIn * AnimalIn;
            int free = 0;
            for (int i = first; i < end; i++)
            {
                Slot s = _slots[i];
                if (!s.Used) { free++; continue; }
                if (s.Go == null || s.At == null || s.Root == null || !s.Go.activeInHierarchy) continue;   // Read lets it go
                if ((s.Root.position - player).sqrMagnitude > outSq) { Release(s); free++; continue; }
                Look(s);
            }
            if (free == 0) return;
            IList spawned;
            try { spawned = Creatures(); }
            catch (Exception e)
            {
                _poolsDict = null;   // not asked again this session
                if (_log != null) _log.LogWarning("Replay actors: the animals' list could not be read, none is recorded: " + e.Message);
                return;
            }
            if (spawned == null) return;

            int cands = 0;
            for (int i = 0; i < spawned.Count && cands < _cand.Length; i++)
            {
                Transform t = spawned[i] as Transform;
                if (t == null) continue;
                GameObject go = t.gameObject;
                int id = go.GetInstanceID();
                int kind;
                bool known = _kindOf.TryGetValue(id, out kind);
                if (!go.activeInHierarchy || (known && !OfClass(kind, wanted)) || _bad.Contains(id) || Followed(go)) continue;
                float d = (t.position - player).sqrMagnitude;
                if (d > inSq) continue;
                // A name read allocates: once per creature near the runner.
                if (!known)
                {
                    kind = CreatureKind(PrefabName(go.name));
                    if (_kindOf.Count > 4000) _kindOf.Clear();
                    _kindOf[id] = kind;
                    if (!OfClass(kind, wanted)) continue;
                }
                if (!Ready(go)) continue;
                _cand[cands] = go;
                _candShark[cands] = kind == 3;
                _candD[cands++] = d;
            }
            for (int slot = first; slot < end && cands > 0; slot++)
            {
                if (_slots[slot].Used) continue;
                // The water class's last slot is the shark's alone: eight fish
                // followed first would keep it out for as long as they stay.
                bool sharkOnly = wanted == 2 && slot == end - 1;
                int best = -1;
                for (int c = 0; c < cands; c++)
                    if ((!sharkOnly || _candShark[c]) && (best < 0 || _candD[c] < _candD[best])) best = c;
                if (best < 0) continue;
                TryTake(_slots[slot], _cand[best], false, true);
                cands--;
                _cand[best] = _cand[cands];
                _candShark[best] = _candShark[cands];
                _candD[best] = _candD[cands];
            }
            for (int c = 0; c < _cand.Length; c++) _cand[c] = null;
        }

        private int Candidates(IList list, Vector3 player, float inSq, int cands)
        {
            if (list == null) return cands;
            for (int i = 0; i < list.Count && cands < _cand.Length; i++)
            {
                GameObject go = list[i] as GameObject;
                if (go == null || !go.activeInHierarchy || Followed(go) || _bad.Contains(go.GetInstanceID())) continue;
                float d = (go.transform.position - player).sqrMagnitude;
                if (d > inSq || !Ready(go)) continue;
                _cand[cands] = go;
                _candD[cands++] = d;
            }
            return cands;
        }

        private GameObject Boss()
        {
            object t = _tracker != null ? _tracker() : null;
            if ((t as UnityEngine.Object) == null || _boss == null) return null;
            return _boss(t) as GameObject;
        }

        private bool Followed(GameObject go)
        {
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i].Used && ReferenceEquals(_slots[i].Go, go)) return true;
            return false;
        }

        /// False while its animator has not started (the frame it spawned):
        /// it has no layers or parameters to read yet, and is asked again
        /// at the next pass, 0.2 s on.
        private static bool Ready(GameObject go)
        {
            Animator an = go.GetComponentInChildren<Animator>();
            return an == null || an.isInitialized;
        }

        // A body that cannot be set up is left out; the others go on.
        private void TryTake(Slot s, GameObject go, bool boss, bool animal)
        {
            try { Take(s, go, boss, animal); }
            catch (Exception e) { Bad(s, e); }
        }

        private void Take(Slot s, GameObject go, bool boss, bool animal)
        {
            s.S.Key = go.GetInstanceID();
            s.Used = true;
            s.Last = false;
            s.Boss = boss;
            s.Animal = animal;
            s.Go = go;
            s.An = go.GetComponentInChildren<Animator>();
            s.At = s.An != null ? s.An.transform : go.transform;
            // An animal's root does not turn and lags behind (deer 0.8 m): its place is the animator's object too.
            s.Root = animal ? s.At : go.transform;
            s.Renderers = go.GetComponentsInChildren<Renderer>(true);
            s.Keys = null;
            s.Health = null;
            s.Fires = ActorFire.Spawners(go, _log);
            s.FireSeen = s.Fires != null ? new GameObject[s.Fires.Length] : null;
            s.FireSpent = s.Fires != null ? new GameObject[s.Fires.Length] : null;
            s.S.Burning = false;
            if (_typeSetup != null && _health != null)
            {
                Component setup = go.GetComponent(_typeSetup);
                if (setup == null && boss) setup = go.GetComponentInParent(_typeSetup);
                if (setup == null && boss) setup = go.GetComponentInChildren(_typeSetup);
                if (setup != null) s.Health = _health(setup);
                if (boss && _log != null) _log.LogInfo("Replay actors: the boss is followed (" + go.name + ", health " + (s.Health != null ? "read" : "not found") + ").");
            }

            Shape shape = s.An != null ? ShapeOf(s.An) : null;
            s.Floats = shape != null ? shape.Hashes : null;
            int layers = s.An != null ? s.An.layerCount : 0;
            s.S.Anim.Size(shape != null ? layers : 0, shape != null ? shape.Names : NoNames);
            // Size keeps an array of the same length: nothing of the slot's last actor stays
            // (a fish taken with its Animator off would carry it until it is on camera).
            if (s.S.Anim.P != null) Array.Clear(s.S.Anim.P, 0, s.S.Anim.P.Length);
            for (int i = 0; i < s.S.Anim.Layers; i++) { s.S.Anim.Hash[i] = 0; s.S.Anim.Next[i] = 0; s.S.Anim.Rate[i] = 0f; s.S.Anim.Weight[i] = 0f; }
            s.S.Key = go.GetInstanceID();
            s.S.Kind = (boss ? ActorTrack.BossPrefix : animal ? ActorTrack.AnimalPrefix : "") + PrefabName(go.name);
            s.S.Look = "";
            Look(s);
            s.S.Health = ActorSample.NoHealth;
            s.S.Speed = s.An != null ? s.An.speed : 1f;
            s.S.P = s.Root.position;
            s.S.Anim.Yaw = s.At.eulerAngles.y;
            ReadHealth(s);
        }

        private static readonly string[] NoNames = new string[0];

        private static void Release(Slot s)
        {
            s.Used = false;
            s.Last = false;
            s.Go = null;
            s.An = null;
            s.Root = null;
            s.Renderers = null;
            s.Keys = null;
            s.At = null;
            s.Health = null;
            s.Fires = null;
            s.FireSeen = s.FireSpent = null;
            s.Floats = null;
        }

        private bool _fireSaid;   // the first burning body of a session is logged

        private void ReadHealth(Slot s)
        {
            if (s.Used && s.Fires != null)
            {
                bool burning = ActorFire.Burning(s.Fires, s.FireSeen, s.FireSpent);
                if (burning && !s.S.Burning && !_fireSaid && _log != null)
                {
                    _fireSaid = true;
                    _log.LogInfo("Replay actors: a burning body is followed (" + s.S.Kind + ", " + s.Fires.Length + " fire marker(s)); its flames are recorded.");
                }
                // At every reading while it burns, not only when it starts: lit again within the
                // 7 s its flames outlive a burn, its markers make new flame objects.
                // Not at the reading after it went: its body may have taken them over by then.
                if (burning && !s.Last) ActorFire.Note(s.Fires, s.Go);
                s.S.Burning = burning;
            }
            if (!s.Used || _healthValue == null) return;
            if ((s.Health as UnityEngine.Object) == null) return;
            try { s.S.Health = _healthValue(s.Health); }
            catch (Exception) { s.Health = null; }
        }

        private Shape ShapeOf(Animator an)
        {
            RuntimeAnimatorController rc = an.runtimeAnimatorController;
            if (rc == null || !an.isInitialized) return null;
            Shape shape;
            int id = rc.GetInstanceID();
            if (_shapes.TryGetValue(id, out shape)) return shape;
            List<string> names = new List<string>();
            List<int> hashes = new List<int>();
            AnimatorControllerParameter[] ps = an.parameters;
            for (int i = 0; i < ps.Length; i++)
            {
                if (ps[i].type != AnimatorControllerParameterType.Float) continue;
                names.Add(ps[i].name);
                hashes.Add(ps[i].nameHash);
            }
            shape = new Shape();
            shape.Names = names.ToArray();
            shape.Hashes = hashes.ToArray();
            _shapes[id] = shape;
            return shape;
        }

        // "mutant_male(Clone)003" -> "mutant_male".
        private static string PrefabName(string name)
        {
            if (name == null) return "";
            int clone = name.IndexOf("(Clone)", StringComparison.Ordinal);
            return (clone > 0 ? name.Substring(0, clone) : name).Trim();
        }

        // "2;<scale>;<renderer>=<material>[@rrggbb][@d1d2d3d4],..;<n>:<weight>,.." ("@" for a
        // property block: its tint, its four skin damage values when one is set): the
        // animator object's scale; each SHOWN renderer by name
        // (Data/ActorSet.RendererKeys: the name, "#k" for the k-th more of
        // the same name) with its material and, when its property block
        // tints it, the colour; then the blend shape weights of the n-th of
        // those entries, the first skinned mesh that has any.
        // WHY by name, per renderer (PC 2026-12-22, eight kinds compared
        // renderer by renderer): a live body has a renderer fewer than its
        // prefab (mutantWorldPosition (1)/Sphere is gone), so numbers were
        // off by one from there - a female lost her hair and showed her hit
        // box; a skinny female's skin is a material another of her meshes
        // wears too, so a list of names could not place it; and the pale
        // kinds are a tint in the block (_Color 0.61, 0.73, 0.81).
        // Kept only once a renderer is shown: far away none is.
        private void Look(Slot s)
        {
            s.S.Look = ReadLook(s.Renderers, ref s.Keys, s.At, s.S.Look);
        }

        /// The look of what these renderers show (`keys`: their names, made at
        /// the first call); `was` when it is the same, or when none is shown.
        public string ReadLook(Renderer[] rs, ref string[] keys, Transform at, string was)
        {
            try
            {
                if (rs == null) return was;
                int n = Math.Min(rs.Length, MaxRenderers);
                if (keys == null)
                {
                    string[] names = new string[n];
                    for (int i = 0; i < n; i++) names[i] = rs[i] != null ? rs[i].name : "";
                    keys = ActorSet.RendererKeys(names);
                }
                _sb.Length = 0;
                _sb.Append("2;");
                // Digits by hand: the boss's look is read again every pass,
                // and a number's ToString would allocate each time.
                int hundredths = (int)Math.Round(Mathf.Clamp(at.lossyScale.y, 0f, 1000f) * 100f);
                Digits(_sb, hundredths / 100);
                _sb.Append('.').Append((char)('0' + hundredths / 10 % 10)).Append((char)('0' + hundredths % 10)).Append(';');

                int shown = 0, shapedAt = -1;
                SkinnedMeshRenderer shaped = null;
                for (int i = 0; i < n && shown < MaxShown; i++)
                {
                    Renderer r = rs[i];
                    if (!Shown(r) || r is ParticleSystemRenderer || r is TrailRenderer) continue;
                    // The quad that bends the grass under a body is no part of its look (a cannibal's
                    // "AFS Grass Displacement", an animal's: PC 2026-12-22, never visible on a live one).
                    if (keys[i].IndexOf("isplacement", StringComparison.Ordinal) >= 0) continue;
                    if (shown > 0) _sb.Append(',');
                    _sb.Append(keys[i]).Append('=');
                    Material m = r.sharedMaterial;
                    if (m != null)
                    {
                        string name;
                        int id = m.GetInstanceID();
                        if (!_matNames.TryGetValue(id, out name))
                        {
                            // A name read allocates: once a material.
                            if (_matNames.Count > 2000) _matNames.Clear();
                            name = ActorSet.CleanName(m.name);
                            _matNames[id] = name;
                        }
                        _sb.Append(name);
                    }
                    r.GetPropertyBlock(_block);
                    if (!_block.isEmpty)
                    {
                        Vector4 c = _block.GetVector(ColorId);
                        // "@" for the block itself, then the tint whenever the block sets one,
                        // white too: the prefab's own may not be white.
                        _sb.Append('@');
                        if (c.x > 0f || c.y > 0f || c.z > 0f)
                        {
                            Hex2(_sb, c.x);
                            Hex2(_sb, c.y);
                            Hex2(_sb, c.z);
                        }
                        // The skin's four damage values (blood, wounds, burns): written when one
                        // is set; a clean body's block has them at 0 and the copy puts 0 there.
                        float d1 = _block.GetFloat(Damage1Id), d2 = _block.GetFloat(Damage2Id), d3 = _block.GetFloat(Damage3Id), d4 = _block.GetFloat(Damage4Id);
                        if (d1 > 0.002f || d2 > 0.002f || d3 > 0.002f || d4 > 0.002f)
                        {
                            _sb.Append('@');
                            Hex2(_sb, d1);
                            Hex2(_sb, d2);
                            Hex2(_sb, d3);
                            Hex2(_sb, d4);
                        }
                    }
                    SkinnedMeshRenderer sk = r as SkinnedMeshRenderer;
                    if (shaped == null && sk != null && sk.sharedMesh != null && sk.sharedMesh.blendShapeCount > 0) { shaped = sk; shapedAt = shown; }
                    shown++;
                }
                if (shown == 0) return was;   // asked again at the next pass

                _sb.Append(';');
                if (shaped != null)
                {
                    Digits(_sb, shapedAt);
                    _sb.Append(':');
                    int shapes = Math.Min(shaped.sharedMesh.blendShapeCount, MaxBlendShapes);
                    for (int i = 0; i < shapes; i++)
                    {
                        if (i > 0) _sb.Append(',');
                        Digits(_sb, (int)Math.Round(Mathf.Clamp(shaped.GetBlendShapeWeight(i), 0f, 1000f)));
                    }
                }
                return Same(_sb, was) ? was : _sb.ToString();
            }
            catch (Exception) { return was; }
        }

        private static void Hex2(StringBuilder sb, float v)
        {
            int b = (int)Math.Round(Mathf.Clamp01(v) * 255f);
            sb.Append("0123456789abcdef"[b >> 4]).Append("0123456789abcdef"[b & 15]);
        }

        private static void Digits(StringBuilder sb, int v)
        {
            if (v < 0) v = 0;
            if (v >= 10) Digits(sb, v / 10);
            sb.Append((char)('0' + v % 10));
        }

        private static bool Same(StringBuilder sb, string text)
        {
            if (text == null || text.Length != sb.Length) return false;
            for (int i = 0; i < text.Length; i++) if (sb[i] != text[i]) return false;
            return true;
        }

        private static bool Shown(Renderer r)
        {
            return r != null && r.enabled && r.gameObject.activeInHierarchy;
        }

        private const int MaxShown = 48;
        private const int MaxBlendShapes = 64;
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int Damage1Id = Shader.PropertyToID("_Damage1"), Damage2Id = Shader.PropertyToID("_Damage2"),
                                    Damage3Id = Shader.PropertyToID("_Damage3"), Damage4Id = Shader.PropertyToID("_Damage4");
        private readonly Dictionary<int, string> _matNames = new Dictionary<int, string>();
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
    }
}
