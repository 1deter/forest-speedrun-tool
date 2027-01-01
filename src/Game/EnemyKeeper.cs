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
    // Cannibals at a savestate capture, rebuilt after an in-place restore
    // (fix list 2; Data/EnemyRecord has the formats and the matching).
    //
    // All of it seen live through the test bridge (2026-09-24):
    //   mutantController.activeCannibals - the live cannibal roots; all
    //   male kinds share the pooled mutant_male prefab (females
    //   mutant_female) and the spawner makes each its kind by message
    //   (setMaleSkinny, setSkinnyLeader, ...), which leaves
    //   mutantTypeSetup.storeSkinnyBool / storePaleMutantBool /
    //   storeMutantType - enemyType.Type is NOT the kind (a skinny one
    //   read regularMale, a pooled leftover). So a member's kind here is
    //   "<prefab>/<storeMutantType>[/s][/p]".
    //   A family is a spawnMutants (mutantTypeSetup.spawner); its kind is
    //   its settings (amount_*, leader, pale, paintedTribe, ...), rolled at
    //   random by mutantController.setup<Kind>Spawn - a restore's families
    //   came back as other kinds. So the restore builds the captured
    //   families itself, the way updateSpawns does: Instantiate(spawnGo),
    //   settings, the kind list and counters (numActive<Kind>Spawns,
    //   numActiveSpawns), enabled, invokeSpawn(), addToWorldSpawns();
    //   invokeSpawn's first checkSpawn spawns a surface family at once.
    //   Cave families spawn only with a player in the caves within 130 m,
    //   so those are started directly. Members spawn from the "enemies"
    //   pool at the spawner; spawnMutants.fixMutantPosition moves one (a
    //   moved cannibal slept, woke when approached and fought normally -
    //   author).
    //   Sleep: a family rebuilt 20 m from the player came back awake. The
    //   AI is PlayMaker FSMs on the _BASE child; asleep = action_sleepingFSM
    //   in "sleeping". mutantFollowerFunctions.switchToSleep() sends
    //   "toSetSleep": the cannibal walks to action_sleepingFSM's sleepPos
    //   (the spawner by default) and sleeps - set sleepPos to where it
    //   stands first and it sleeps on the spot (seen live, v0.24.18).
    //   But the game decides sleep itself: mutantDayCycle.initWakeUp, 5 s
    //   after a member is enabled, wakes it at once if sleepBlocker is set
    //   (set by searching, never cleared - pooled cannibals keep it) and
    //   keeps it asleep if its family is a sleepingSpawn (which invokeSpawn
    //   re-rolls). So the rebuild clears sleepBlocker, marks a family with
    //   sleepers a sleeping spawn and calls initWakeUp at once; after the
    //   game's own call, sleepers that walked off are set back on their
    //   spot - a sleeper stays asleep when moved (v0.24.21-22, bridge).
    //   The leader is spawnMutants.leaderGo; its kind gets "/L".
    // ------------------------------------------------------------------
    public sealed class EnemyKeeper
    {
        private static readonly string[] KindLists =
        {
            "allRegularSpawns", "allSkinnySpawns", "allSkinnyPaleSpawns", "allPaintedSpawns",
            "allPaleSpawns", "allCreepySpawns", "allSkinnedSpawns", "allSleepingSpawns", "allCaveSpawns"
        };

        // The counter setup<Kind>Spawn raises for a list (IL, 2026-09-24).
        private static readonly string[,] Counters =
        {
            { "allRegularSpawns", "numActiveRegularSpawns" },
            { "allSkinnySpawns", "numActiveSkinnySpawns" },
            { "allSkinnyPaleSpawns", "numActiveSkinnyPaleSpawns" },
            { "allPaintedSpawns", "numActivePaintedSpawns" },
            { "allPaleSpawns", "numActivePaleSpawns" },
            { "allCreepySpawns", "numActiveCreepySpawns" },
            { "allSkinnedSpawns", "numActiveSkinnedSpawns" },
        };

        // spawnMutants fields that are runtime state, not the family.
        private static readonly string[] NotSettings =
        {
            "alreadySpawned", "nameCount", "checkPlayerDist", "doLeader", "debugAddToLists", "debugMovement"
        };

        private readonly ManualLogSource _log;
        private bool _bound;
        private Type _ctrlType;
        private FieldInfo _controller;      // static Scene.MutantControler
        private FieldInfo _active;          // mutantController.activeCannibals
        private FieldInfo _babies;          // mutantController.activeBabies
        private FieldInfo _worldCannibals;  // mutantController.activeWorldCannibals (the surface families')
        private FieldInfo _updatingCaves;   // mutantController.updatingCaves (updateCaveSpawns runs)
        private FieldInfo _caveAt;          // mutantController.count (which of allCaveSpawns it is at)
        private FieldInfo _spawnGo;         // mutantController.spawnGo
        private FieldInfo _horde;           // mutantController.hordeModeActive
        private FieldInfo _setupBreak;      // mutantController.setupBreak (1 s after each setup)
        private FieldInfo _worldSpawns;     // mutantController.allWorldSpawns
        private MethodInfo _startSetup;     // mutantController.startSetupFamilies()
        private MethodInfo _despawnGo;      // mutantController.despawnGo(GameObject)
        private PropertyInfo _noEnemies;    // static Cheats.NoEnemies
        private Type _typeSetup;            // mutantTypeSetup
        private FieldInfo _spawner, _health, _skinny, _pale, _mutantType;
        private FieldInfo _healthValue;     // EnemyHealth.Health
        private Type _enemyType;
        private PropertyInfo _enemyTypeValue; // enemyType.Type (old files only)
        private Type _spawnType;            // spawnMutants
        private FieldInfo _members;         // spawnMutants.allMembers
        private FieldInfo _leaderGo;        // spawnMutants.leaderGo
        private Type _follower;             // mutantFollowerFunctions
        private MethodInfo _switchToSleep;  // mutantFollowerFunctions.switchToSleep()
        private FieldInfo _alreadySpawned;
        private FieldInfo _sleepingSpawn;   // spawnMutants.sleepingSpawn
        private FieldInfo _onCeiling;       // spawnMutants.paleOnCeiling
        private Type _dayCycle;             // mutantDayCycle
        private FieldInfo _sleepBlocker;    // mutantDayCycle.sleepBlocker
        private MethodInfo _initWakeUp;     // mutantDayCycle.initWakeUp()
        private MethodInfo _fixPosition, _invokeSpawn, _addToWorldSpawns;
        private readonly List<FieldInfo> _settings = new List<FieldInfo>();

        public string Status { get; private set; }

        /// realtimeSinceStartup when the last Rebuild placed its members
        /// (before its sleep check, which runs ~4.5 s longer).
        public float PlacedAt { get; private set; }

        private bool SetupLocked(MonoBehaviour ctrl)
        {
            try { return _setupBreak != null && _setupBreak.FieldType == typeof(bool) && (bool)_setupBreak.GetValue(ctrl); }
            catch (Exception) { return false; }
        }

        public EnemyKeeper(ManualLogSource log)
        {
            _log = log;
            Status = "not bound";
        }

        private bool Ready
        {
            get
            {
                return _active != null && _spawner != null && _fixPosition != null && _members != null &&
                       _spawnGo != null && _invokeSpawn != null && _addToWorldSpawns != null && _despawnGo != null;
            }
        }

        private bool Bind()
        {
            if (_bound) return Ready;
            _bound = true;
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            Type scene = GameBridge.FindGameType("TheForest.Utils.Scene");
            if (scene != null) _controller = scene.GetField("MutantControler", stat);
            _ctrlType = GameBridge.FindGameType("mutantController");
            if (_ctrlType != null)
            {
                _active = _ctrlType.GetField("activeCannibals", inst);
                _babies = _ctrlType.GetField("activeBabies", inst);
                _worldCannibals = _ctrlType.GetField("activeWorldCannibals", inst);
                _updatingCaves = _ctrlType.GetField("updatingCaves", inst);
                _caveAt = _ctrlType.GetField("count", inst);
                if (_caveAt != null && _caveAt.FieldType != typeof(int)) _caveAt = null;
                _spawnGo = _ctrlType.GetField("spawnGo", inst);
                _horde = _ctrlType.GetField("hordeModeActive", inst);
                _setupBreak = _ctrlType.GetField("setupBreak", inst);
                _worldSpawns = _ctrlType.GetField("allWorldSpawns", inst);
                _startSetup = _ctrlType.GetMethod("startSetupFamilies", inst, null, Type.EmptyTypes, null);
                _despawnGo = _ctrlType.GetMethod("despawnGo", inst, null, new[] { typeof(GameObject) }, null);
            }
            Type cheats = GameBridge.FindGameType("Cheats");
            if (cheats != null) _noEnemies = cheats.GetProperty("NoEnemies", stat);

            _typeSetup = GameBridge.FindGameType("mutantTypeSetup");
            if (_typeSetup != null)
            {
                _spawner = _typeSetup.GetField("spawner", inst);
                _health = _typeSetup.GetField("health", inst);
                _skinny = _typeSetup.GetField("storeSkinnyBool", inst);
                _pale = _typeSetup.GetField("storePaleMutantBool", inst);
                _mutantType = _typeSetup.GetField("storeMutantType", inst);
            }
            _follower = GameBridge.FindGameType("mutantFollowerFunctions");
            if (_follower != null) _switchToSleep = _follower.GetMethod("switchToSleep", inst, null, Type.EmptyTypes, null);
            _dayCycle = GameBridge.FindGameType("mutantDayCycle");
            if (_dayCycle != null)
            {
                _sleepBlocker = _dayCycle.GetField("sleepBlocker", inst);
                _initWakeUp = _dayCycle.GetMethod("initWakeUp", inst, null, Type.EmptyTypes, null);
            }
            Type health = GameBridge.FindGameType("EnemyHealth");
            if (health != null) _healthValue = health.GetField("Health", inst);
            _enemyType = GameBridge.FindGameType("enemyType");
            if (_enemyType != null) _enemyTypeValue = _enemyType.GetProperty("Type", inst);

            _spawnType = GameBridge.FindGameType("spawnMutants");
            if (_spawnType != null)
            {
                _members = _spawnType.GetField("allMembers", inst);
                _leaderGo = _spawnType.GetField("leaderGo", inst);
                _alreadySpawned = _spawnType.GetField("alreadySpawned", inst);
                _sleepingSpawn = _spawnType.GetField("sleepingSpawn", inst);
                _onCeiling = _spawnType.GetField("paleOnCeiling", inst);
                _fixPosition = _spawnType.GetMethod("fixMutantPosition", inst, null, new[] { typeof(Transform), typeof(Vector3) }, null);
                _invokeSpawn = _spawnType.GetMethod("invokeSpawn", inst, null, Type.EmptyTypes, null);
                _addToWorldSpawns = _spawnType.GetMethod("addToWorldSpawns", inst, null, Type.EmptyTypes, null);
                FieldInfo[] fields = _spawnType.GetFields(inst | BindingFlags.DeclaredOnly);
                for (int i = 0; i < fields.Length; i++)
                {
                    Type ft = fields[i].FieldType;
                    if (ft != typeof(int) && ft != typeof(bool) && ft != typeof(float)) continue;
                    if (Array.IndexOf(NotSettings, fields[i].Name) >= 0) continue;
                    _settings.Add(fields[i]);
                }
            }

            Status = "list:" + (_controller != null && _active != null) + " family:" + (_spawner != null && _members != null) +
                     " kind:" + (_skinny != null && _pale != null && _mutantType != null) +
                     " health:" + (_health != null && _healthValue != null) +
                     " build:" + (_spawnGo != null && _invokeSpawn != null && _addToWorldSpawns != null && _alreadySpawned != null) +
                     " clear:" + (_startSetup != null && _despawnGo != null) +
                     " place:" + (_fixPosition != null) + " sleep:" + (_switchToSleep != null && _sleepingSpawn != null && _sleepBlocker != null && _initWakeUp != null) +
                     " leader:" + (_leaderGo != null) + " settings:" + _settings.Count;
            _log.LogInfo("EnemyKeeper bound. " + Status);
            return Ready;
        }

        private MonoBehaviour Controller()
        {
            return _controller != null ? _controller.GetValue(null) as MonoBehaviour : null;
        }

        // ------------------------------------------------------------------
        // Reading the live cannibals

        private struct Cannibal
        {
            public GameObject Go;
            public Component Setup;
            public MonoBehaviour Spawner;
            public string Kind;
        }

        private string KindOf(GameObject go, Component setup)
        {
            string name = go.name;
            int clone = name.IndexOf("(Clone)", StringComparison.Ordinal);
            string prefab = clone > 0 ? name.Substring(0, clone) : name;
            try
            {
                // An enum: a plain (int) cast threw and dropped the kind (v0.24.17).
                int type = _mutantType != null ? Convert.ToInt32(_mutantType.GetValue(setup), CultureInfo.InvariantCulture) : 0;
                bool skinny = _skinny != null && (bool)_skinny.GetValue(setup);
                bool pale = _pale != null && (bool)_pale.GetValue(setup);
                return prefab + "/" + type.ToString(CultureInfo.InvariantCulture) + (skinny ? "/s" : "") + (pale ? "/p" : "");
            }
            catch (Exception) { return prefab; }
        }

        private Cannibal Read(GameObject go)
        {
            Cannibal c = new Cannibal();
            c.Go = go;
            c.Setup = go != null ? go.GetComponent(_typeSetup) : null;
            if (c.Setup == null) return c;
            c.Spawner = _spawner.GetValue(c.Setup) as MonoBehaviour;
            c.Kind = KindOf(go, c.Setup);
            try
            {
                GameObject leader = c.Spawner != null && _leaderGo != null ? _leaderGo.GetValue(c.Spawner) as GameObject : null;
                if (leader != null && leader == go) c.Kind += "/L";
            }
            catch (Exception) { }
            return c;
        }

        private List<Cannibal> LiveCannibals()
        {
            List<Cannibal> list = new List<Cannibal>();
            MonoBehaviour ctrl = Controller();
            IList active = ctrl != null ? _active.GetValue(ctrl) as IList : null;
            if (active == null) return list;
            for (int i = 0; i < active.Count; i++)
            {
                GameObject go = active[i] as GameObject;
                if (go == null || !go.activeInHierarchy) continue;
                Cannibal c = Read(go);
                if (c.Setup != null) list.Add(c);
            }
            return list;
        }

        private string ListsHolding(MonoBehaviour ctrl, GameObject spawner)
        {
            List<string> names = new List<string>();
            for (int i = 0; i < KindLists.Length; i++)
            {
                FieldInfo f = _ctrlType.GetField(KindLists[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                IList list = f != null ? f.GetValue(ctrl) as IList : null;
                if (list != null && list.Contains(spawner)) names.Add(KindLists[i]);
            }
            if (names.Count == 0 && _unlisted.Contains(spawner)) names.Add("allCaveSpawns");
            return string.Join("+", names.ToArray());
        }

        // ------------------------------------------------------------------
        // Capture

        /// Members (EnemyRecord) and their families (FamilyRecord).
        public void Capture(List<string> members, List<string> families, out string note)
        {
            note = "";
            if (!Bind()) { note = "enemies: not bound (" + Status + ")"; return; }
            try
            {
                MonoBehaviour ctrl = Controller();
                List<Cannibal> live = LiveCannibals();
                Dictionary<MonoBehaviour, int> index = new Dictionary<MonoBehaviour, int>();
                for (int i = 0; i < live.Count; i++)
                {
                    Cannibal c = live[i];
                    int family;
                    if (c.Spawner == null) family = 1000 + i;
                    else if (!index.TryGetValue(c.Spawner, out family))
                    {
                        index[c.Spawner] = family = index.Count;
                        families.Add(RecordFamily(ctrl, c.Spawner, family).Encode());
                    }

                    EnemyRecord r = new EnemyRecord();
                    r.Family = family;
                    r.Type = c.Kind;
                    r.Position = c.Go.transform.position;
                    r.Yaw = c.Go.transform.eulerAngles.y;
                    r.Health = ReadHealth(c.Setup);
                    Component sleep = Fsm(c.Go, "action_sleepingFSM");
                    r.Asleep = IsAsleep(sleep);
                    if (r.Asleep) r.Pose = SleepersDown.Read(c.Go, sleep);
                    if (r.Pose == null) r.Turn = BodyTurns.Read(c.Go);
                    members.Add(r.Encode());
                }
                note = live.Count + " cannibal(s) in " + index.Count + " famil" + (index.Count == 1 ? "y" : "ies");
            }
            catch (Exception ex) { note = "enemies: capture failed (" + ex.Message + ")"; }
        }

        private FamilyRecord RecordFamily(MonoBehaviour ctrl, MonoBehaviour spawner, int index)
        {
            FamilyRecord f = new FamilyRecord();
            f.Index = index;
            f.Position = spawner.transform.position;
            f.Yaw = spawner.transform.eulerAngles.y;
            f.List = ListsHolding(ctrl, spawner.gameObject);
            for (int i = 0; i < _settings.Count; i++)
            {
                object v = _settings[i].GetValue(spawner);
                f.Settings.Add(new KeyValuePair<string, string>(_settings[i].Name,
                    Convert.ToString(v, CultureInfo.InvariantCulture)));
            }
            return f;
        }

        private int ReadHealth(Component setup)
        {
            try
            {
                object h = _health != null ? _health.GetValue(setup) : null;
                return h != null && _healthValue != null ? (int)_healthValue.GetValue(h) : -1;
            }
            catch (Exception) { return -1; }
        }

        private void WriteHealth(Component setup, int value)
        {
            if (value <= 0) return;
            try
            {
                object h = _health != null ? _health.GetValue(setup) : null;
                if (h != null && _healthValue != null) _healthValue.SetValue(h, value);
            }
            catch (Exception) { }
        }

        // ------------------------------------------------------------------
        // Restore: rebuild the captured families

        /// Why a rebuild cannot run now, or null.
        public string CannotRebuild()
        {
            if (!Bind()) return "positions: not bound (" + Status + ")";
            MonoBehaviour ctrl = Controller();
            if (ctrl == null) return "positions: no spawn controller";
            try
            {
                if (_horde != null && (bool)_horde.GetValue(ctrl)) return "positions: horde mode";
                if (_noEnemies != null && (bool)_noEnemies.GetValue(null, null)) return "positions: enemies off in this game";
            }
            catch (Exception) { }
            return null;
        }

        /// After an in-place restore on the surface, with its setup lock
        /// clear (~1.5 s): runs the game's family setup (so its spawn loop
        /// is alive - the restore's own run dies partway), replaces the
        /// families it would roll with the captured ones, and puts every
        /// captured cannibal back. `done` gets the log note; once `stale`
        /// says a newer restore began, it stops without one.
        public IEnumerator Rebuild(List<string> familyEntries, List<string> memberEntries, Action<string> done, Func<bool> stale = null)
        {
            string why = CannotRebuild();
            if (why != null) { done(why); yield break; }

            List<FamilyRecord> families = new List<FamilyRecord>();
            for (int i = 0; i < familyEntries.Count; i++)
            {
                FamilyRecord f;
                if (FamilyRecord.TryDecode(familyEntries[i], out f)) families.Add(f);
            }
            List<EnemyRecord> members = new List<EnemyRecord>();
            for (int i = 0; i < memberEntries.Count; i++)
            {
                EnemyRecord r;
                if (EnemyRecord.TryDecode(memberEntries[i], out r)) members.Add(r);
            }

            MonoBehaviour ctrl = Controller();
            string setupNote;
            // A setup within 1 s of the last one does nothing, and the
            // families built below would stand beside the last ones (a
            // restart soon after another, T-1046).
            float lockFrom = Time.realtimeSinceStartup;
            while (SetupLocked(ctrl) && Time.realtimeSinceStartup - lockFrom < 1.5f)
            {
                yield return null;
                if (stale != null && stale()) yield break;
            }
            float locked = Time.realtimeSinceStartup - lockFrom;
            // The cannibals the setup before this one sent away go 1 s after it (despawnGo),
            // which is when its lock ends too: run in that same frame, this setup listed them
            // once more, the pool handed the same objects to the families built below, and
            // the second despawn took those a second later (PC 2026-12-22: a RESTART 0.9 s
            // after a restore, 18 placed, 1 left). So until they are gone.
            ForgetOldLeaving();   // once, before the wait: the wait itself must not age them out
            int leaving = StillLeaving(ctrl);
            int leavingAtFirst = leaving;
            while (leaving > 0 && Time.realtimeSinceStartup - lockFrom < LeavingWait)
            {
                yield return null;
                if (stale != null && stale()) yield break;
                leaving = StillLeaving(ctrl);
            }
            if (leavingAtFirst > 0)
            {
                string waited = ((Time.realtimeSinceStartup - lockFrom - locked) * 1000f).ToString("0", CultureInfo.InvariantCulture);
                if (leaving == 0)
                    _log.LogInfo("EnemyKeeper: waited " + waited + " ms for " + leavingAtFirst + " cannibal(s) of the setup before to despawn - this setup runs after them.");
                else
                    _log.LogWarning("EnemyKeeper: " + leaving + " cannibal(s) of the setup before are still there after " + waited +
                                    " ms - this setup runs anyway, and its new cannibals may be despawned with them a second later.");
            }
            // What the rebuild before this one spawned and the setup below will not send away:
            // its families' babies. A rebuild that ran to its end despawned them itself (the
            // capture lists cannibals only, so they are "members the capture did not have");
            // one cut short by this restore left them, 4 more live babies each time (PC
            // 2026-12-22: a RESTART 0.6 s into a replay, activeBabies 20 after five).
            int leftOver = DespawnLastRebuildsOthers(ctrl);
            if (leftOver > 0)
                _log.LogInfo("EnemyKeeper: " + leftOver + " member(s) of the rebuild before this one that the game's setup leaves (babies) despawned.");
            // Still locked after the wait (game time slowed or paused): this setup will do
            // nothing, and the list of the one before stays as it is.
            bool noted = !SetupLocked(ctrl);
            if (noted) NoteLeaving(ctrl);
            try
            {
                // Despawns every cannibal, destroys the world families, zeroes
                // the counters and starts updateSpawns (game-notes). After a
                // Full load the game's own call is held (SetupHold); this
                // one passes.
                SetupHold.RunOwn(delegate { _startSetup.Invoke(ctrl, null); });
                // A setup that did nothing (its start delay, no enemies, the plane crash)
                // sends nobody away: it sets no lock either.
                if (noted && !SetupLocked(ctrl)) _leaving.Clear();
                setupNote = "setup run" + (locked > 0.05f ? " (after its " + locked.ToString("0.0", CultureInfo.InvariantCulture) + " s lock)" : "");
            }
            catch (Exception ex) { done("positions: the game's setup failed (" + (ex.InnerException ?? ex).Message + ")"); yield break; }
            // The old cannibals go 1 s on whatever happens here (despawnGo),
            // and the setup lists them before it first yields (IL, T-1046):
            // the new ones can come now, in the restore's own hitch.
            yield return null;
            if (stale != null && stale()) yield break;

            // Build every captured world family; cave families are scene
            // objects that stay - found again by position.
            Dictionary<int, MonoBehaviour> built = new Dictionary<int, MonoBehaviour>();
            int made = 0, cave = 0, failed = 0;
            for (int i = 0; i < families.Count; i++)
            {
                FamilyRecord f = families[i];
                MonoBehaviour sm = null;
                try
                {
                    if (f.List.IndexOf("allCaveSpawns", StringComparison.Ordinal) >= 0)
                    {
                        sm = FindCaveSpawner(ctrl, f, built, families.GetRange(i + 1, families.Count - i - 1));
                        if (sm != null) { cave++; StartSpawn(sm); }
                    }
                    else
                    {
                        sm = BuildFamily(ctrl, f);
                        if (sm != null) made++;
                    }
                }
                catch (Exception ex)
                {
                    _log.LogWarning("EnemyKeeper: family " + f.Index + " not built: " + (ex.InnerException ?? ex).Message);
                }
                if (sm != null) built[f.Index] = sm;
                else failed++;
            }

            // For a replay that hides the live enemies: the members of these come before
            // the game lists them anywhere else it reads (RebuiltMembers).
            _rebuilt.Clear();
            foreach (KeyValuePair<int, MonoBehaviour> kv in built) if (kv.Value != null) _rebuilt.Add(kv.Value);
            _rebuiltMembers = _members;

            string familyNote = "families: " + setupNote + ", " + made + " rebuilt" + (cave > 0 ? ", " + cave + " cave" : "") +
                              (failed > 0 ? ", " + failed + " not found / failed" : "");
            string positions = null;
            IEnumerator place = PlaceBuilt(built, members, 1.5f, delegate(string n) { positions = n; });
            while (place.MoveNext())
            {
                yield return place.Current;
                if (stale != null && stale()) yield break;
            }
            done(familyNote + " | " + positions);
        }

        // What the last setup run here sent away: active then, each despawned 1 s later.
        private static readonly List<GameObject> _leaving = new List<GameObject>();
        private const float LeavingWait = 2.5f;   // from the rebuild's start: the lock's 1.5 s and a second

        private static float _leavingAt = -1000f;
        // Game time, as the despawn's own second is (a pause stops both). After this long
        // they went long ago; one listed again is the pool's object in a new family.
        private const float LeavingFor = 2f;

        private static void ForgetOldLeaving()
        {
            if (Time.time - _leavingAt > LeavingFor || Time.time < _leavingAt) _leaving.Clear();
        }

        private void NoteLeaving(MonoBehaviour ctrl)
        {
            _leaving.Clear();
            _leavingAt = Time.time;
            try
            {
                IList active = ctrl != null && _active != null ? _active.GetValue(ctrl) as IList : null;
                for (int i = 0; active != null && i < active.Count; i++)
                {
                    GameObject go = active[i] as GameObject;
                    if (go != null && go.activeInHierarchy) _leaving.Add(go);
                }
            }
            catch (Exception) { _leaving.Clear(); }
        }

        /// How many of them the game still lists. One that is gone, or back as another
        /// family's member, is dropped: the list empties itself.
        private int StillLeaving(MonoBehaviour ctrl)
        {
            if (_leaving.Count == 0) return 0;
            try
            {
                IList active = ctrl != null && _active != null ? _active.GetValue(ctrl) as IList : null;
                for (int i = _leaving.Count - 1; i >= 0; i--)
                {
                    GameObject go = _leaving[i];
                    if (go == null || !go.activeInHierarchy || active == null || !active.Contains(go)) _leaving.RemoveAt(i);
                }
            }
            catch (Exception) { _leaving.Clear(); }
            return _leaving.Count;
        }

        private static readonly List<MonoBehaviour> _rebuilt = new List<MonoBehaviour>();   // the last Rebuild's spawners
        private static FieldInfo _rebuiltMembers;                                           // spawnMutants.allMembers

        private static readonly List<GameObject> _others = new List<GameObject>();

        /// Despawns the last Rebuild's live members that are not in activeCannibals (the
        /// setup despawns those itself). Returns how many.
        private int DespawnLastRebuildsOthers(MonoBehaviour ctrl)
        {
            int n = 0;
            try
            {
                _others.Clear();
                RebuiltMembers(_others);
                if (_others.Count == 0 || _despawnGo == null) return 0;
                IList active = ctrl != null && _active != null ? _active.GetValue(ctrl) as IList : null;
                for (int i = 0; i < _others.Count; i++)
                {
                    GameObject go = _others[i];
                    if (go == null || !go.activeInHierarchy) continue;
                    if (active != null && active.Contains(go)) continue;
                    ctrl.StartCoroutine((IEnumerator)_despawnGo.Invoke(ctrl, new object[] { go }));
                    n++;
                }
            }
            catch (Exception ex) { _log.LogWarning("EnemyKeeper: the last rebuild's babies were not despawned: " + (ex.InnerException ?? ex).Message); }
            _others.Clear();
            return n;
        }

        /// The live members of the families the last Rebuild made (spawnMutants.allMembers),
        /// added to `into`. They exist from the spawn routine's first frame.
        public static void RebuiltMembers(List<GameObject> into)
        {
            if (_rebuiltMembers == null) return;
            for (int i = _rebuilt.Count - 1; i >= 0; i--)
            {
                if (_rebuilt[i] == null) { _rebuilt.RemoveAt(i); continue; }   // its family is gone
                IList list;
                try { list = _rebuiltMembers.GetValue(_rebuilt[i]) as IList; }
                catch (Exception) { continue; }
                if (list == null) continue;
                for (int k = 0; k < list.Count; k++)
                {
                    GameObject go = list[k] as GameObject;
                    if (go != null) into.Add(go);
                }
            }
        }

        // A savestate restore is still placing enemies (Modules/SavestateModule wraps its
        // enemy steps after a restore or a load in Placing): they are moved to their captured
        // places, rebuilt, or sent to sleep seconds after the restore itself returned. A
        // replay that hides the live enemies (Game/ReplayEnemies) freezes them only after it.
        private static readonly List<int> _placingIds = new List<int>();
        private static readonly List<float> _placingSince = new List<float>();
        private static int _placingSeq;

        /// The step still running has its members on their spots already (a
        /// Rebuild past its placement: what is left is a sleeper's fix-up
        /// and the setup hold's window). Who stops time for the first move
        /// (T-1179) need not wait for the rest.
        public static bool MembersPlaced;

        /// Game time when they were placed. The game's despawn of the ones
        /// the placement sent away (despawnGo: old cannibals, a rebuilt
        /// family's babies) lands 1 s of game time later.
        public static float PlacedTime = -1000f;

        /// The despawns of the last placement may still be on their way,
        /// whether its step is still running or not.
        public static bool Clearing
        {
            get { float since = Time.time - PlacedTime; return since >= 0f && since < DespawnsAfter; }
        }
        private const float DespawnsAfter = 1.2f;

        /// Returns the step's token for PlacingEnd.
        public static int PlacingBegin()
        {
            MembersPlaced = false;
            _placingIds.Add(++_placingSeq);
            _placingSince.Add(Time.realtimeSinceStartup);
            return _placingSeq;
        }

        public static void PlacingEnd(int token)
        {
            int at = _placingIds.IndexOf(token);
            if (at < 0) return;
            _placingIds.RemoveAt(at);
            _placingSince.RemoveAt(at);
        }

        /// A step counts for 45 s at most: one that never ends (abandoned with its host, a
        /// nested step that threw) would otherwise hold it for good, and a later restore
        /// does not renew it. The longest step waits 30 s.
        public static bool Restoring
        {
            get
            {
                float now = Time.realtimeSinceStartup;
                for (int i = _placingIds.Count - 1; i >= 0; i--)
                    if (now - _placingSince[i] >= 45f) { _placingIds.RemoveAt(i); _placingSince.RemoveAt(i); }
                return _placingIds.Count > 0;
            }
        }

        /// After a restore in a cave: the cave families' spawners are scene
        /// objects that stay, and a Quick load leaves the live cannibals
        /// alone, so each captured family is found by position, its live
        /// members moved back (or the family spawned anew when some are
        /// missing), and members older respawns orphaned are despawned.
        /// Surface families are left to the game, which removes them 30 s
        /// into a cave (PlayerStats.InACave -> doRemoveWorldMutants).
        /// `done` gets the log note.
        public IEnumerator RestoreCave(List<string> familyEntries, List<string> memberEntries, float maxWait, Action<string> done,
                                       Func<bool> stale = null)
        {
            string why = CannotRebuild();
            if (why != null) { done(why); yield break; }
            MonoBehaviour ctrl = Controller();

            int orphans = 0;
            try { orphans = DespawnOrphans(ctrl); }
            catch (Exception ex) { _log.LogWarning("EnemyKeeper: orphan cleanup failed: " + (ex.InnerException ?? ex).Message); }

            List<EnemyRecord> all = new List<EnemyRecord>();
            for (int i = 0; i < memberEntries.Count; i++)
            {
                EnemyRecord r;
                if (EnemyRecord.TryDecode(memberEntries[i], out r)) all.Add(r);
            }
            Dictionary<int, MonoBehaviour> built = new Dictionary<int, MonoBehaviour>();
            int caveFamilies = 0, started = 0, raised = 0, again = 0, bodies = 0;
            _madeAs.Clear();
            List<int> notStarted = new List<int>();
            List<FamilyRecord> families = new List<FamilyRecord>();
            for (int i = 0; i < familyEntries.Count; i++)
            {
                FamilyRecord f;
                if (FamilyRecord.TryDecode(familyEntries[i], out f) && f.InCave) families.Add(f);
            }
            while (families.Count > 0)
            {
                FamilyRecord f = families[0];
                families.RemoveAt(0);
                caveFamilies++;
                List<EnemyRecord> want = new List<EnemyRecord>();
                for (int k = 0; k < all.Count; k++) if (all[k].Family == f.Index) want.Add(all[k]);
                MonoBehaviour sm = FindCaveSpawner(ctrl, f, built, families);
                if (sm == null)
                {
                    if (want.Count == 0) continue;
                    try { sm = BuildCaveSpawner(ctrl, f); }
                    catch (Exception ex) { _log.LogWarning("EnemyKeeper: a cave family's spawner could not be made again: " + (ex.InnerException ?? ex).Message); }
                    if (sm == null) continue;
                    again++;
                    notStarted.Add(f.Index);
                    built[f.Index] = sm;
                    continue;
                }
                // The live family is kept and moved when it still has every
                // captured member; otherwise (killed since, or not spawned
                // by the game yet - farther than its 130 m) it is spawned
                // anew, the old members despawned first.
                // Also for one that is spawned only later (SpawnTheGone).
                if (want.Count > 0 && RaiseAmounts(sm, f)) raised++;
                if (!HasMembers(sm, want) && sm.gameObject.activeInHierarchy)
                {
                    DespawnMembers(ctrl, sm);
                    StartSpawn(sm);
                    started++;
                }
                else if (want.Count > 0) notStarted.Add(f.Index);
                built[f.Index] = sm;
            }
            if (again > 0)
            {
                try { bodies = DespawnBodies(ctrl); }
                catch (Exception ex) { _log.LogWarning("EnemyKeeper: a dead family's bodies were not sent away: " + (ex.InnerException ?? ex).Message); }
            }
            List<EnemyRecord> members = new List<EnemyRecord>();
            for (int i = 0; i < all.Count; i++) if (built.ContainsKey(all[i].Family)) members.Add(all[i]);

            string note = "cave: " + (orphans > 0 ? orphans + " orphaned member(s) despawned, " : "") +
                          built.Count + " of " + caveFamilies + " cave famil" + (caveFamilies == 1 ? "y" : "ies") + " found" +
                          (again > 0 ? " (" + again + " made again, its last member had died)" : "") +
                          (bodies > 0 ? ", " + bodies + " dead body(ies) despawned" : "") +
                          (started > 0 ? ", " + started + " spawned anew" : "") +
                          (raised > 0 ? ", " + raised + " given back the number(s) the dead had taken off" : "");
            if (built.Count == 0) { done(note); yield break; }
            string positions = null;
            IEnumerator place = PlaceBuilt(built, members, maxWait, delegate(string n) { positions = n; }, notStarted, stale);
            while (place.MoveNext())
            {
                yield return place.Current;
                if (stale != null && stale()) yield break;
            }
            done(note + " | " + positions);
        }

        /// The game's setup has just sent every cannibal away: a cave family it had spawned before counts as
        /// spawned all the same, and would never come again in this world. The ones without a live member may; babies
        /// the setup left behind go first, their family brings them again.
        public int LetCavesSpawnAgain()
        {
            int n = 0;
            try
            {
                MonoBehaviour ctrl = Bind() ? Controller() : null;
                IList list = ctrl != null && _alreadySpawned != null ? CaveSpawners(ctrl) : null;
                IList babies = _babies != null && ctrl != null ? _babies.GetValue(ctrl) as IList : null;
                for (int i = 0; list != null && i < list.Count; i++)
                {
                    MonoBehaviour sm = SpawnerOf(list[i]);
                    if (sm == null || !(bool)_alreadySpawned.GetValue(sm) || AnyGrownMember(sm, babies)) continue;
                    DespawnMembers(ctrl, sm);
                    _alreadySpawned.SetValue(sm, false);
                    n++;
                }
            }
            catch (Exception ex) { _log.LogWarning("EnemyKeeper: cave families not let in again: " + (ex.InnerException ?? ex).Message); }
            return n;
        }

        private MonoBehaviour SpawnerOf(object go)
        {
            GameObject g = go as GameObject;
            return g != null ? g.GetComponent(_spawnType) as MonoBehaviour : null;
        }

        private bool AnyGrownMember(MonoBehaviour sm, IList babies)
        {
            IList list = _members.GetValue(sm) as IList;
            for (int i = 0; list != null && i < list.Count; i++)
            {
                GameObject go = list[i] as GameObject;
                if (IsMember(go, sm) && (babies == null || !babies.Contains(go))) return true;
            }
            return false;
        }

        /// A live member of this spawner. Its list keeps the ones the game sent away, and the pool hands the
        /// same objects to other families.
        private bool IsMember(GameObject go, MonoBehaviour sm)
        {
            if (go == null || !go.activeInHierarchy) return false;
            Component setup = go.GetComponent(_typeSetup);
            UnityEngine.Object own = setup != null ? _spawner.GetValue(setup) as UnityEngine.Object : null;
            return own == null || own == sm;
        }

        // updateCaveSpawns has one before it that is off: the next physics step switches it on. At one that is on it stands
        // still, and updatingCaves stays true (IL).
        private bool CavesComingOn(MonoBehaviour ctrl)
        {
            if (!SwitchingCavesOn()) return false;
            if (_caveAt == null) return true;
            IList list = CaveSpawners(ctrl);
            int at = (int)_caveAt.GetValue(ctrl);
            if (list == null || at < 0 || at >= list.Count) return false;
            GameObject go = list[at] as GameObject;
            MonoBehaviour sm = go != null ? go.GetComponent(_spawnType) as MonoBehaviour : null;
            return sm != null && !sm.enabled;
        }

        /// The game may still be switching the cave spawners on, one a physics step (after InACave). Its
        /// loop can also stand at one that is on already: wait for the end with a limit.
        public bool SwitchingCavesOn()
        {
            try
            {
                MonoBehaviour ctrl = Bind() ? Controller() : null;
                return ctrl != null && _updatingCaves != null && (bool)_updatingCaves.GetValue(ctrl);
            }
            catch (Exception) { return false; }
        }

        /// The player's own game, in a cave, is back in the world of a replay's start (T-2518): the surface
        /// families there are the start's. They go as the game sends them away 30 s into a cave
        /// (removeWorldMutants), and the ones the player's game still had come instead. Out of the cave
        /// meanwhile, the game starts families of its own: `inCave` false = nothing is built. `built`: the
        /// player's families stand in the world (a sleeper's fix-up goes on after it).
        public IEnumerator SurfaceFamiliesInCave(List<string> familyEntries, List<string> memberEntries, Func<bool> inCave,
                                                 Action built, Action<string> done, Func<bool> stale)
        {
            string why = CannotRebuild();
            if (why != null) { done(why); yield break; }
            MonoBehaviour ctrl = Controller();
            List<GameObject> spawners = new List<GameObject>();
            List<GameObject> going = new List<GameObject>();
            int babies = 0;
            try
            {
                IList world = _worldSpawns != null ? _worldSpawns.GetValue(ctrl) as IList : null;
                for (int i = 0; world != null && i < world.Count; i++)
                {
                    GameObject go = world[i] as GameObject;
                    if (go != null) spawners.Add(go);
                }
                IList live = _worldCannibals != null ? _worldCannibals.GetValue(ctrl) as IList : null;
                for (int i = 0; live != null && i < live.Count; i++)
                {
                    GameObject go = live[i] as GameObject;
                    if (go != null && go.activeInHierarchy && !going.Contains(go)) going.Add(go);
                }
                AddMembersOf(spawners, _active.GetValue(ctrl) as IList, going);
                babies = going.Count;
                AddMembersOf(spawners, _babies != null ? _babies.GetValue(ctrl) as IList : null, going);
                babies = going.Count - babies;
                for (int i = 0; i < going.Count; i++)
                    ctrl.StartCoroutine((IEnumerator)_despawnGo.Invoke(ctrl, new object[] { going[i] }));
                // A rebuild right after this one waits for them too (StillLeaving).
                _leaving.Clear();
                _leaving.AddRange(going);
                _leavingAt = Time.time;
            }
            catch (Exception ex) { done("surface: the start's families not sent away (" + (ex.InnerException ?? ex).Message + ")"); yield break; }

            // They go a second of game time later. Their spawners after them, as in the game's own order.
            float from = Time.time;
            while (Time.time - from < 3f && AnyActive(going))
            {
                yield return null;
                if (stale()) yield break;
            }
            for (int i = 0; i < spawners.Count; i++) if (spawners[i] != null) UnityEngine.Object.Destroy(spawners[i]);
            string note = "surface: " + (going.Count - babies) + " cannibal(s)" + (babies > 0 ? " and " + babies + " baby(ies)" : "") +
                          " of the replay's start sent away";
            if (!inCave()) { done(note + ", out of the cave since"); yield break; }
            SetInt(ctrl, "numActiveSpawns", 0);
            for (int i = 0; i < Counters.GetLength(0); i++) SetInt(ctrl, Counters[i, 1], 0);

            Dictionary<int, MonoBehaviour> made = new Dictionary<int, MonoBehaviour>();
            for (int i = 0; i < familyEntries.Count; i++)
            {
                FamilyRecord f;
                if (!FamilyRecord.TryDecode(familyEntries[i], out f) || f.InCave) continue;
                try
                {
                    MonoBehaviour sm = BuildFamily(ctrl, f);
                    if (sm == null) continue;
                    // In a cave the game's own check spawns none here, but would on the way out: once is enough.
                    sm.CancelInvoke("checkSpawn");
                    StartSpawn(sm);
                    made[f.Index] = sm;
                }
                catch (Exception ex) { _log.LogWarning("EnemyKeeper: surface family " + f.Index + " not built: " + (ex.InnerException ?? ex).Message); }
            }
            if (made.Count == 0) { done(note); yield break; }
            built();
            List<EnemyRecord> members = new List<EnemyRecord>();
            for (int i = 0; i < memberEntries.Count; i++)
            {
                EnemyRecord r;
                if (EnemyRecord.TryDecode(memberEntries[i], out r) && made.ContainsKey(r.Family)) members.Add(r);
            }
            string positions = null;
            IEnumerator place = PlaceBuilt(made, members, 1.5f, delegate(string n) { positions = n; });
            while (place.MoveNext())
            {
                yield return place.Current;
                if (stale()) yield break;
            }
            done(note + ", " + made.Count + " famil" + (made.Count == 1 ? "y" : "ies") + " of the player's rebuilt | " + positions);
        }

        /// Whether any captured family is a surface one.
        public static bool AnySurface(List<string> familyEntries)
        {
            FamilyRecord f;
            for (int i = 0; familyEntries != null && i < familyEntries.Count; i++)
                if (FamilyRecord.TryDecode(familyEntries[i], out f) && !f.InCave) return true;
            return false;
        }

        private void AddMembersOf(List<GameObject> spawners, IList live, List<GameObject> into)
        {
            for (int i = 0; live != null && i < live.Count; i++)
            {
                GameObject go = live[i] as GameObject;
                if (go == null || !go.activeInHierarchy || into.Contains(go)) continue;
                Component setup = go.GetComponent(_typeSetup);
                MonoBehaviour sm = setup != null ? _spawner.GetValue(setup) as MonoBehaviour : null;
                if (sm != null && spawners.Contains(sm.gameObject)) into.Add(go);
            }
        }

        private static bool AnyActive(List<GameObject> list)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] != null && list[i].activeInHierarchy) return true;
            return false;
        }

        private void SetInt(MonoBehaviour ctrl, string name, int value)
        {
            FieldInfo f = _ctrlType.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null && f.FieldType == typeof(int)) f.SetValue(ctrl, value);
        }

        /// Whether a spawner's live members hold every captured one (kind).
        private bool HasMembers(MonoBehaviour sm, List<EnemyRecord> want)
        {
            IList list = _members.GetValue(sm) as IList;
            if (list == null) return false;
            List<EnemyRecord.Live> keys = new List<EnemyRecord.Live>();
            for (int i = 0; i < list.Count; i++)
            {
                GameObject go = list[i] as GameObject;
                if (!IsMember(go, sm)) continue;
                Cannibal c = Read(go);
                if (c.Setup == null) continue;
                EnemyRecord.Live k;
                k.Family = 0;
                k.Type = c.Kind;
                keys.Add(k);
            }
            if (keys.Count < want.Count) return false;
            int whole;
            int[] match = EnemyRecord.Match(want, keys, out whole);
            for (int i = 0; i < match.Length; i++) if (match[i] < 0) return false;
            return true;
        }

        private void DespawnMembers(MonoBehaviour ctrl, MonoBehaviour sm)
        {
            IList list = _members.GetValue(sm) as IList;
            if (list == null) return;
            List<GameObject> live = new List<GameObject>();
            for (int i = 0; i < list.Count; i++)
            {
                GameObject go = list[i] as GameObject;
                if (IsMember(go, sm)) live.Add(go);
            }
            for (int i = 0; i < live.Count; i++)
                ctrl.StartCoroutine((IEnumerator)_despawnGo.Invoke(ctrl, new object[] { live[i] }));
        }

        /// A cave spawner's doSpawn clears allMembers and spawns anew; the
        /// game's setup despawns activeCannibals first but never
        /// activeBabies, so a restore's respawn doubled the babies (author,
        /// v0.24.49: 7 -> 14 per Quick load). Despawns every active cannibal
        /// or baby of a cave spawner that is not in its spawner's members.
        private int DespawnOrphans(MonoBehaviour ctrl)
        {
            FieldInfo lf = _ctrlType.GetField("allCaveSpawns", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            IList caves = lf != null ? lf.GetValue(ctrl) as IList : null;
            if (caves == null) return 0;
            List<GameObject> live = new List<GameObject>();
            FieldInfo[] lists = { _active, _babies };
            for (int l = 0; l < lists.Length; l++)
            {
                IList list = lists[l] != null ? lists[l].GetValue(ctrl) as IList : null;
                if (list == null) continue;
                for (int i = 0; i < list.Count; i++)
                {
                    GameObject go = list[i] as GameObject;
                    if (go != null && go.activeInHierarchy && !live.Contains(go)) live.Add(go);
                }
            }
            int n = 0;
            for (int i = 0; i < live.Count; i++)
            {
                Component setup = live[i].GetComponent(_typeSetup);
                MonoBehaviour sm = setup != null ? _spawner.GetValue(setup) as MonoBehaviour : null;
                if (sm == null || !caves.Contains(sm.gameObject)) continue;
                IList mine = _members.GetValue(sm) as IList;
                if (mine != null && mine.Contains(live[i])) continue;
                ctrl.StartCoroutine((IEnumerator)_despawnGo.Invoke(ctrl, new object[] { live[i] }));
                n++;
            }
            return n;
        }

        /// Dead ones whose spawner went with them: two that died asleep lay on beside the ones that came again (live,
        /// 2027-01-01), and DespawnOrphans knows an orphan by its spawner. A surface family's are the game's.
        private int DespawnBodies(MonoBehaviour ctrl)
        {
            IList world = _worldCannibals != null ? _worldCannibals.GetValue(ctrl) as IList : null;
            UnityEngine.Object[] all = UnityEngine.Object.FindObjectsOfType(_typeSetup);
            int n = 0;
            for (int i = 0; i < all.Length; i++)
            {
                Component setup = all[i] as Component;
                if (setup == null || (_spawner.GetValue(setup) as MonoBehaviour) != null || world != null && world.Contains(setup.gameObject)) continue;
                Component h = _health != null ? _health.GetValue(setup) as Component : null;
                if (h == null || _healthValue == null || (int)_healthValue.GetValue(h) > 0) continue;
                ctrl.StartCoroutine((IEnumerator)_despawnGo.Invoke(ctrl, new object[] { setup.gameObject }));
                n++;
            }
            return n;
        }

        /// Waits (at most `maxWait` s) until every family in `built` has its
        /// captured members with their kinds, then puts each member back,
        /// despawns members the capture did not have and puts sleepers
        /// back to sleep on their spot. `done` gets the "positions" note.
        /// `cave`: a member that matches no captured one takes the place of a missing one of its family, instead
        /// of being sent away: a cave family comes once, so the cave would stay empty. It is a cave when
        /// `notStarted` is given: the families in it were not spawned by this restore (their members were there).
        private IEnumerator PlaceBuilt(Dictionary<int, MonoBehaviour> built, List<EnemyRecord> members, float maxWait,
                                       Action<string> done, List<int> notStarted = null, Func<bool> stale = null)
        {
            bool cave = notStarted != null;
            int watch = cave ? ++_watch : 0;   // the one of the cave restore before ends
            MonoBehaviour ctrl = Controller();
            // A surface family spawns on its first checkSpawn (invoked at
            // once), every member in the spawn routine's first frame (IL,
            // v0.24.45). Wait until each family has its captured members,
            // at most 1.5 s (the old fixed wait): meanwhile they stand awake
            // at the spawner.
            float spawnStart = Time.realtimeSinceStartup;
            float until = spawnStart + maxWait;
            int late = 0;
            yield return null;
            while (Time.realtimeSinceStartup < until && !AllSpawned(built, members))
            {
                if (cave && SpawnTheGone(built, notStarted, ref late)) until = Mathf.Max(until, Time.realtimeSinceStartup + 1.5f);
                yield return null;
            }
            float spawnWait = Time.realtimeSinceStartup - spawnStart;
            int off = 0;   // cave spawners the game has not switched on yet: they can spawn nobody
            for (int i = 0; cave && i < notStarted.Count; i++)
                if (built[notStarted[i]] != null && !built[notStarted[i]].gameObject.activeInHierarchy) off++;

            int placed = 0, extra = 0, missing = 0, grounded = 0, unblocked = 0, sleepFamilies = 0, standIns = 0;
            StringBuilder others = new StringBuilder();
            IList babies = cave && _babies != null ? _babies.GetValue(ctrl) as IList : null;
            StringBuilder drops = new StringBuilder();
            List<Cannibal> sleepers = new List<Cannibal>();
            BodyTurns turns = new BodyTurns(IsMember);   // which way the others faced (T-2278)
            SleepersDown down = new SleepersDown(IsAsleep);   // how they lay (T-1254)
            SleepersKept kept = new SleepersKept(IsMember, SleepNow, down);   // no noise wakes them yet (T-2279)
            List<Vector3> sleepAt = new List<Vector3>();
            List<float> sleepYaw = new List<float>();
            List<Vector3> lieAt = new List<Vector3>();   // where one still awake goes to sleep
            List<Watched> watched = new List<Watched>();
            foreach (KeyValuePair<int, MonoBehaviour> kv in built)
            {
                List<EnemyRecord> want = new List<EnemyRecord>();
                for (int i = 0; i < members.Count; i++) if (members[i].Family == kv.Key) want.Add(members[i]);

                List<Cannibal> have = new List<Cannibal>();
                List<EnemyRecord.Live> keys = new List<EnemyRecord.Live>();
                IList list = kv.Value != null ? _members.GetValue(kv.Value) as IList : null;
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        GameObject go = list[i] as GameObject;
                        if (!IsMember(go, kv.Value)) continue;
                        Cannibal c = Read(go);
                        if (c.Setup == null) continue;
                        have.Add(c);
                        EnemyRecord.Live k;
                        k.Family = 0;
                        k.Type = c.Kind;
                        keys.Add(k);
                    }
                }

                int whole;
                int[] match = EnemyRecord.Match(want, keys, out whole);
                bool[] used = new bool[have.Count];
                if (cave)
                {
                    bool[] free = new bool[have.Count];
                    for (int i = 0; i < have.Count; i++) free[i] = babies == null || !babies.Contains(have[i].Go);
                    bool[] standIn = EnemyRecord.StandIns(want, keys, free, match);
                    for (int i = 0; i < want.Count; i++)
                    {
                        if (!standIn[i]) continue;
                        standIns++;
                        others.Append(others.Length > 0 ? ", " : "").Append(keys[match[i]].Type).Append(" for ").Append(want[i].Type);
                        EnemyRecord other = want[i];
                        other.Health = 0;   // its own kind's, not the captured one's
                        want[i] = other;
                    }
                }

                // invokeSpawn re-rolls sleepingSpawn (updateSpawnConditions);
                // a family with sleepers at capture is a sleeping family, so
                // the game's own initWakeUp (5 s after a member is enabled)
                // keeps them asleep instead of waking them (game-notes).
                bool anyAsleep = false;
                for (int i = 0; i < want.Count; i++) if (want[i].Asleep) anyAsleep = true;
                if (anyAsleep && _sleepingSpawn != null && kv.Value != null)
                {
                    try { _sleepingSpawn.SetValue(kv.Value, true); sleepFamilies++; } catch (Exception) { }
                }
                bool ceiling = cave && OnCeiling(kv.Value);
                for (int i = 0; i < want.Count; i++)
                {
                    if (match[i] < 0) { missing++; continue; }
                    used[match[i]] = true;
                    // One that sleeps under a cave's ceiling belongs in the air.
                    Vector3 ground;
                    bool found = Ground(want[i].Position, out ground);
                    Vector3 at = ceiling && want[i].Asleep ? want[i].Position : ground;
                    bool hung = KeptPlace.Hung(ceiling, found ? (float?)(want[i].Position.y - ground.y) : null);
                    float drop = want[i].Position.y - at.y;
                    if (drop > 0.3f)
                    {
                        grounded++;
                        drops.Append(drops.Length > 0 ? ", " : "").Append("family ").Append(kv.Key).Append(' ')
                             .Append(drop.ToString("0.0", CultureInfo.InvariantCulture)).Append(" m");
                    }
                    SleepersTurned.Forget(have[match[i]].Go);
                    if (ClearSleepBlocker(have[match[i]].Go)) unblocked++;
                    Place(kv.Value, have[match[i]], want[i], at);
                    placed++;
                    // One that hung from a ceiling: its turn says nothing.
                    if (want[i].Turn != null && !hung) turns.Add(have[match[i]].Go, kv.Value, want[i].Turn.Value);
                    if (cave) watched.Add(Watch(kv.Value, have[match[i]], want[i], at, ceiling));
                    if (want[i].Asleep)
                    {
                        sleepers.Add(have[match[i]]); sleepAt.Add(at); sleepYaw.Add(want[i].Yaw);
                        // Never in the air: it would run about instead (Ground). One of the ceiling is set up there once it sleeps (KeepPlaces).
                        lieAt.Add(ceiling ? ground : at);
                        // Where the game puts one of a cave as it goes to sleep: otherwise where it was spawned.
                        if (cave) SetSleepPos(have[match[i]].Go, lieAt[lieAt.Count - 1]);
                        // The game decides sleep 5 s after a member is
                        // enabled; until then it is awake, sees the player
                        // and runs about (author, v0.24.21). Decide now.
                        InitWakeUp(have[match[i]].Go);
                        kept.Add(have[match[i]].Go, kv.Value, Fsm(have[match[i]].Go, "action_sleepingFSM"), Fsm(have[match[i]].Go, "global_brainFSM"));
                        if (want[i].Pose != null)
                        {
                            Component setup = have[match[i]].Setup, sleep = Fsm(have[match[i]].Go, "action_sleepingFSM");
                            down.Add(have[match[i]].Go, sleep, want[i].Pose, hung,
                                     hung ? null : SleepersTurned.Hold(have[match[i]].Go, kv.Value, sleep, want[i].Pose.Yaw, IsMember, IsAsleep,
                                                                       delegate { int h = ReadHealth(setup); return h <= 0 && h != -1; }));
                        }
                    }
                }
                // Members the capture did not have (killed before it).
                for (int i = 0; i < have.Count; i++)
                {
                    if (used[i]) continue;
                    try { ctrl.StartCoroutine((IEnumerator)_despawnGo.Invoke(ctrl, new object[] { have[i].Go })); extra++; }
                    catch (Exception) { }
                }
            }

            PlacedAt = Time.realtimeSinceStartup;
            MembersPlaced = true;
            PlacedTime = Time.time;
            if (turns.Count > 0 && ctrl != null) ctrl.StartCoroutine(turns.Keep());
            // The surface's have none: they can be placed beside a cave's, whose watch goes on (SurfaceFamiliesInCave).
            if (watched.Count > 0) _keeping = KeepPlaces(watched, watch, stale);

            // After the game's own initWakeUp (5 s after enable): a sleeper
            // may have walked off before it fell asleep; one asleep stays
            // asleep when moved (bridge, v0.24.21), so set it back on its
            // spot. One still awake gets the sleep order to its spot.
            int slept = 0, ordered = 0;
            if (sleepers.Count > 0)
            {
                // 4.5 s in which time ran: the wake-up is the game's, in game time (T-1179).
                float sleepFrom = Core.RanClock.Now;
                while (Core.RanClock.Now - sleepFrom < 4.5f)
                {
                    kept.Tick();
                    down.Tick(Core.RanClock.Now - sleepFrom);   // also while the world waits for the first move
                    yield return null;
                }
                for (int i = 0; i < sleepers.Count; i++)
                {
                    GameObject go = sleepers[i].Go;
                    if (go == null || !go.activeInHierarchy) continue;
                    if (IsAsleep(go))
                    {
                        go.transform.position = sleepAt[i];
                        if (!cave)
                        {
                            go.transform.rotation = Quaternion.Euler(0f, sleepYaw[i], 0f);   // see KeepPlaces
                            down.TurnAgain(go);
                        }
                        slept++;
                    }
                    else if (PutToSleep(go, lieAt[i])) ordered++;
                }
            }

            int noFamily = 0;
            for (int i = 0; i < members.Count; i++) if (members[i].Family >= 1000) noFamily++;

            done("positions: " + placed + " of " + members.Count + " placed" +
                 (grounded > 0 ? " (" + grounded + " captured in the air, put on the ground: " + drops + ")" : "") +
                 ", " + unblocked + " sleep blocker(s) cleared, " + sleepFamilies + " sleeping famil" + (sleepFamilies == 1 ? "y" : "ies") +
                 (sleepers.Count > 0 ? ", " + slept + " of " + sleepers.Count + " asleep on their spot" +
                                       (ordered > 0 ? " (" + ordered + " still awake, sent to sleep)" : "") + down.Note() + kept.Note() : "") +
                 (turns.Count > 0 ? ", " + turns.Count + " turned as captured" : "") +
                 (late > 0 ? ", " + late + " famil" + (late == 1 ? "y" : "ies") + " gone or not there yet, spawned in the wait" : "") +
                 (off > 0 ? ", " + off + " with the spawner's object off" : "") +
                 (standIns > 0 ? ", " + standIns + " of another kind (" + others + ")" : "") +
                 (missing > 0 ? ", " + missing + " not spawned" : "") +
                 (extra > 0 ? ", " + extra + " extra despawned" : "") +
                 (noFamily > 0 ? ", " + noFamily + " without a family" : "") +
                 ", members spawned in " + spawnWait.ToString("0.00", CultureInfo.InvariantCulture) + " s");
        }

        /// A cave family that was not spawned anew, as it was there or its spawner still off, and has no live
        /// member now: it is spawned after all. True when one was.
        private bool SpawnTheGone(Dictionary<int, MonoBehaviour> built, List<int> notStarted, ref int late)
        {
            bool any = false;
            MonoBehaviour ctrl = Controller();
            IList babies = _babies != null && ctrl != null ? _babies.GetValue(ctrl) as IList : null;
            for (int i = notStarted.Count - 1; i >= 0; i--)
            {
                MonoBehaviour sm = built[notStarted[i]];
                if (sm == null || !sm.gameObject.activeInHierarchy || AnyGrownMember(sm, babies)) continue;
                notStarted.RemoveAt(i);
                DespawnMembers(ctrl, sm);   // its babies: they come again with it
                FamilyRecord f;
                if (_madeAs.TryGetValue(sm, out f)) ApplySettings(sm, f);   // whatever its Start made of them
                StartSpawn(sm);
                late++;
                any = true;
            }
            return any;
        }

        private bool OnCeiling(MonoBehaviour sm)
        {
            try { return sm != null && _onCeiling != null && (bool)_onCeiling.GetValue(sm); }
            catch (Exception) { return false; }
        }

        private sealed class Watched
        {
            public GameObject Go;
            public MonoBehaviour Spawner;
            public string Kind;
            public Vector3 At;
            public bool Ceiling;        // of a ceiling family, hanging or not
            public float Off;            // m off its place when last looked at
            public Component Sleep;      // its action_sleepingFSM
            public KeptPlace Place;
        }

        private static int _watch;

        private Watched Watch(MonoBehaviour sm, Cannibal c, EnemyRecord r, Vector3 at, bool ceiling)
        {
            Watched w = new Watched();
            w.Go = c.Go;
            w.Spawner = sm;
            w.Kind = r.Type;
            w.At = at;
            w.Ceiling = ceiling;
            w.Sleep = Fsm(c.Go, "action_sleepingFSM");
            w.Place = new KeptPlace(r.Asleep);
            return w;
        }

        private IEnumerator _keeping;

        /// Every frame, from the module.
        public void TickPlaces()
        {
            if (_keeping == null) return;
            try { if (!_keeping.MoveNext()) _keeping = null; }
            catch (Exception e)
            {
                _keeping = null;
                _log.LogWarning("EnemyKeeper: cave cannibals are no longer kept on their places, " + e.GetType().Name + ": " + e.Message);
            }
        }

        /// The game moves some of a cave's cannibals after they were put back, two of three about 27 m up
        /// (T-2603): they are set back whenever it does (Data/KeptPlace). Says at its end what it did.
        ///
        /// Written as the one write that held in game (the bridge's at 9 s, v0.24.520's gate): the place alone, from
        /// a module's Tick. From a coroutine and with the turn set right after the place, every frame from 1 s on, it did
        /// not hold; why is not known. The turn is Place's.
        private IEnumerator KeepPlaces(List<Watched> all, int watch, Func<bool> stale)
        {
            float from = Core.RanClock.Now, ran = 0f;
            while (ran <= KeptPlace.For && watch == _watch && (stale == null || !stale()))
            {
                bool frozen = ReplayEnemies.Holding && !Restoring;   // a replay keeps them where they are
                for (int i = 0; i < all.Count && !frozen; i++)
                {
                    Watched w = all[i];
                    // Only while it is this family's: the pool hands the same objects on.
                    if (!IsMember(w.Go, w.Spawner)) continue;
                    Transform t = w.Go.transform;
                    Vector3 off = t.position - w.At;
                    float up = off.y;
                    w.Off = off.magnitude;
                    off.y = 0f;
                    if (!w.Place.Step(ran, IsAsleep(w.Sleep), off.magnitude, up)) continue;
                    t.position = w.At;
                }
                yield return null;
                ran = Core.RanClock.Now - from;
            }
            StringBuilder s = new StringBuilder();
            int moved = 0;
            for (int i = 0; i < all.Count; i++)
            {
                KeptPlace k = all[i].Place;
                if (k.Times == 0) continue;
                moved++;
                s.Append(s.Length > 0 ? "; " : "").Append(all[i].Kind).Append(' ')
                 .Append(k.Highest.ToString("0.0", CultureInfo.InvariantCulture)).Append(" m up at most, ")
                 .Append(k.Times).Append(" time(s), ").Append(k.First.ToString("0.0", CultureInfo.InvariantCulture)).Append(" to ")
                 .Append(k.Last.ToString("0.0", CultureInfo.InvariantCulture)).Append(" s after, ")
                 .Append(k.FirstAsleep ? "asleep" : "awake").Append(", ").Append(all[i].Off.ToString("0.0", CultureInfo.InvariantCulture)).Append(" m off it when last seen")
                 .Append(all[i].Ceiling ? ", of a ceiling family" : ", not of a ceiling family");
            }
            if (moved > 0)
                _log.LogInfo("EnemyKeeper: " + moved + " of " + all.Count + " cave cannibal(s) were off their captured places and set back: " + s + ".");
        }

        // Live cannibals in activeCannibals; -1 when unreadable.
        private int AliveCount(MonoBehaviour ctrl)
        {
            try
            {
                IList list = _active != null && ctrl != null ? _active.GetValue(ctrl) as IList : null;
                if (list == null) return -1;
                int n = 0;
                for (int i = 0; i < list.Count; i++) if ((list[i] as UnityEngine.Object) != null) n++;
                return n;
            }
            catch (Exception) { return -1; }
        }

        // Every rebuilt family has at least as many active members as were
        // captured in it.
        private bool AllSpawned(Dictionary<int, MonoBehaviour> built, List<EnemyRecord> members)
        {
            foreach (KeyValuePair<int, MonoBehaviour> kv in built)
            {
                int want = 0;
                for (int i = 0; i < members.Count; i++) if (members[i].Family == kv.Key) want++;
                if (want == 0) continue;
                IList list = kv.Value != null ? _members.GetValue(kv.Value) as IList : null;
                if (list == null) return false;
                // The kind too, not just the count: mutantTypeSetup stores
                // it (storeSkinnyBool / storeMutantType, read by KindOf) a
                // few fixed updates after the spawn, from initDefaultParams.
                // Read at once, a skinny family matched nothing after a Full
                // load (bridge, v0.24.48: "0 of 12 placed").
                List<EnemyRecord> wanted = new List<EnemyRecord>();
                for (int i = 0; i < members.Count; i++) if (members[i].Family == kv.Key) wanted.Add(members[i]);
                List<EnemyRecord.Live> keys = new List<EnemyRecord.Live>();
                for (int i = 0; i < list.Count; i++)
                {
                    GameObject go = list[i] as GameObject;
                    if (!IsMember(go, kv.Value)) continue;
                    Cannibal c = Read(go);
                    if (c.Setup == null) continue;
                    EnemyRecord.Live k;
                    k.Family = 0;
                    k.Type = c.Kind;
                    keys.Add(k);
                }
                if (keys.Count < want) return false;
                int whole;
                int[] match = EnemyRecord.Match(wanted, keys, out whole);
                for (int i = 0; i < match.Length; i++) if (match[i] < 0) return false;
            }
            return true;
        }

        private void ApplySettings(MonoBehaviour sm, FamilyRecord f)
        {
            for (int i = 0; i < f.Settings.Count; i++)
            {
                FieldInfo field = _spawnType.GetField(f.Settings[i].Key, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field == null || _settings.IndexOf(field) < 0) continue;
                try
                {
                    object v = System.Convert.ChangeType(f.Settings[i].Value, field.FieldType, CultureInfo.InvariantCulture);
                    field.SetValue(sm, v);
                }
                catch (Exception) { }
            }
        }

        private MonoBehaviour BuildFamily(MonoBehaviour ctrl, FamilyRecord f)
        {
            GameObject prefab = _spawnGo.GetValue(ctrl) as GameObject;
            if (prefab == null) return null;
            GameObject go = UnityEngine.Object.Instantiate(prefab, f.Position, Quaternion.Euler(0f, f.Yaw, 0f)) as GameObject;
            MonoBehaviour sm = go != null ? go.GetComponent(_spawnType) as MonoBehaviour : null;
            if (sm == null) { if (go != null) UnityEngine.Object.Destroy(go); return null; }

            ApplySettings(sm, f);

            // The kind lists and their counters, as setup<Kind>Spawn does.
            string[] lists = f.List.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lists.Length; i++)
            {
                FieldInfo lf = _ctrlType.GetField(lists[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                IList list = lf != null ? lf.GetValue(ctrl) as IList : null;
                if (list != null && !list.Contains(go)) list.Add(go);
                Bump(ctrl, CounterFor(lists[i]));
            }
            Bump(ctrl, "numActiveSpawns");

            // invokeSpawn's first checkSpawn spawns a surface family at once
            // (the 130 m rule is for cave families) - starting doSpawn too
            // spawned every member twice (v0.24.17: "15 extra despawned").
            sm.enabled = true;
            _invokeSpawn.Invoke(sm, null);
            _addToWorldSpawns.Invoke(sm, null);
            return sm;
        }

        /// A cave family's checkSpawn spawns only with a player in the caves
        /// within 130 m; start its members now, and mark it spawned so
        /// checkSpawn never repeats it. A spawner that is off stays off: the game's loops that switch the cave
        /// on (updateSpawns, updateCaveSpawns) take the nearest first and stand still for good at one that is
        /// on already (IL), so the rest of the cave gets no cannibals. Its routines run all the same.
        private void StartSpawn(MonoBehaviour sm)
        {
            if (_alreadySpawned != null) _alreadySpawned.SetValue(sm, true);
            if (!sm.gameObject.activeInHierarchy) return;
            sm.StartCoroutine("doSpawn");
        }

        private static string CounterFor(string list)
        {
            for (int i = 0; i < Counters.GetLength(0); i++)
                if (Counters[i, 0] == list) return Counters[i, 1];
            return null;
        }

        private void Bump(MonoBehaviour ctrl, string counter)
        {
            if (counter == null) return;
            FieldInfo f = _ctrlType.GetField(counter, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f == null || f.FieldType != typeof(int)) return;
            f.SetValue(ctrl, (int)f.GetValue(ctrl) + 1);
        }

        private IList CaveSpawners(MonoBehaviour ctrl)
        {
            FieldInfo lf = _ctrlType.GetField("allCaveSpawns", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return lf != null ? lf.GetValue(ctrl) as IList : null;
        }

        /// The captured family's spawner in this world (FamilyRecord.Pick). `taken`: the families found so far; `others`:
        /// the captured ones still without one.
        private MonoBehaviour FindCaveSpawner(MonoBehaviour ctrl, FamilyRecord f, Dictionary<int, MonoBehaviour> taken, List<FamilyRecord> others)
        {
            IList known = CaveSpawners(ctrl);
            if (known == null) return null;
            List<object> list = new List<object>();
            foreach (object o in known) list.Add(o);
            for (int i = 0; i < _unlisted.Count; i++) if (!list.Contains(_unlisted[i])) list.Add(_unlisted[i]);
            List<MonoBehaviour> at = new List<MonoBehaviour>();
            List<FamilyRecord> live = new List<FamilyRecord>();
            for (int i = 0; i < list.Count; i++)
            {
                GameObject go = list[i] as GameObject;
                if (go == null || (go.transform.position - f.Position).sqrMagnitude > 64f) continue;
                MonoBehaviour sm = go.GetComponent(_spawnType) as MonoBehaviour;
                if (sm == null || taken.ContainsValue(sm)) continue;
                at.Add(sm);
                live.Add(RecordFamily(ctrl, sm, 0));
            }
            int own = f.Pick(live, others);
            return own >= 0 ? at[own] : null;
        }

        /// A captured cave family whose spawner is gone: the game destroys it with its last member (IL), and only a load of
        /// the world brings it back. So another cave spawner is copied to its place and given its settings. It is not
        /// spawned here: SpawnTheGone does that a frame later, once its own Start ran. Null when there is none to copy.
        private MonoBehaviour BuildCaveSpawner(MonoBehaviour ctrl, FamilyRecord f)
        {
            IList list = CaveSpawners(ctrl);
            if (list == null || _alreadySpawned == null) return null;
            MonoBehaviour from = null;
            float nearest = 0f;
            for (int i = 0; i < list.Count; i++)
            {
                GameObject go = list[i] as GameObject;
                MonoBehaviour sm = go != null && go.activeInHierarchy ? go.GetComponent(_spawnType) as MonoBehaviour : null;
                if (sm == null) continue;
                float away = (go.transform.position - f.Position).sqrMagnitude;
                // Rather one that is on: it has run already. A copy of one that is off is off too, and spawns all the same.
                if (from != null && (from.enabled != sm.enabled ? from.enabled : away >= nearest)) continue;
                from = sm;
                nearest = away;
            }
            if (from == null) return null;
            // Under an object that is off: nothing on it runs before that number is off.
            GameObject off = new GameObject("ForestOverlay cave spawner (off)");
            off.SetActive(false);
            GameObject made = UnityEngine.Object.Instantiate(from.gameObject, off.transform) as GameObject;
            MonoBehaviour its = made != null ? made.GetComponent(_spawnType) as MonoBehaviour : null;
            if (its == null) { UnityEngine.Object.Destroy(off); return null; }
            // The number the game keeps a spawner's amounts under is the other's: its Start would write those over the
            // captured ones (SpawnMutantGlobalDataBinding, live 2027-01-01), and two would share one number.
            Component[] parts = made.GetComponents<Component>();
            for (int i = 0; i < parts.Length; i++)
                if (parts[i] != null && parts[i].GetType().Name.EndsWith("GlobalDataBinding", StringComparison.Ordinal)) UnityEngine.Object.DestroyImmediate(parts[i]);
            made.transform.position = f.Position;
            made.transform.rotation = Quaternion.Euler(0f, f.Yaw, 0f);
            made.transform.SetParent(from.transform.parent, true);
            UnityEngine.Object.Destroy(off);
            _alreadySpawned.SetValue(its, true);   // or its own look for the player would spawn it a second time
            // The other's members are not its own. Put in anew: emptied, the list could still be the other's.
            _members.SetValue(its, Activator.CreateInstance(_members.FieldType));
            if (_leaderGo != null) _leaderGo.SetValue(its, null);
            made.name = from.name + " (again)";
            ApplySettings(its, f);
            _madeAs[its] = f;
            Bump(ctrl, "numActiveSpawns");         // the game took one off as it destroyed the old one (IL)
            _unlisted.Add(made);
            ctrl.StartCoroutine(ListThem(ctrl));
            return its;
        }

        // The ones this restore made again, and what they are.
        private readonly Dictionary<MonoBehaviour, FamilyRecord> _madeAs = new Dictionary<MonoBehaviour, FamilyRecord>();

        // Cave spawners made again that are not in the game's list yet.
        private readonly List<GameObject> _unlisted = new List<GameObject>();

        // Not while the game goes on through its list (CavesComingOn; over a second after the player came into the cave): it
        // takes the nearest first, by number, and one more that is on would stop it there, the rest of the caves empty.
        // Standing already, it loses nothing: the one that died was on too.
        // `checkSpawn` every 3 s: the game starts that with a spawner as it switches it on (invokeSpawn, IL), and a copy has
        // none; it sends a family far away off and brings it back.
        private IEnumerator ListThem(MonoBehaviour ctrl)
        {
            yield return null;
            for (int i = 0; i < _unlisted.Count; i++)
            {
                MonoBehaviour its = _unlisted[i] != null ? _unlisted[i].GetComponent(_spawnType) as MonoBehaviour : null;
                if (its != null && its.enabled && !its.IsInvoking("checkSpawn")) its.InvokeRepeating("checkSpawn", 3f, 3f);
            }
            while (CavesComingOn(ctrl)) yield return null;
            IList list = CaveSpawners(ctrl);
            for (int i = 0; list != null && i < _unlisted.Count; i++)
                if (_unlisted[i] != null && !list.Contains(_unlisted[i])) list.Add(_unlisted[i]);
            _unlisted.Clear();
        }

        /// See FamilyRecord.MoreThan. True when one was raised.
        private bool RaiseAmounts(MonoBehaviour sm, FamilyRecord f)
        {
            bool any = false;
            for (int i = 0; i < _settings.Count; i++)
            {
                if (_settings[i].FieldType != typeof(int)) continue;
                int? more = f.MoreThan(_settings[i].Name, (int)_settings[i].GetValue(sm));
                if (more == null) continue;
                _settings[i].SetValue(sm, more.Value);
                any = true;
            }
            return any;
        }

        // ------------------------------------------------------------------
        // Sleep (PlayMaker FSMs on the _BASE child, by reflection: PlayMaker
        // is its own assembly and nothing here references it).

        private Component Fsm(GameObject go, string name)
        {
            if (go == null) return null;
            Component[] all = go.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Component c = all[i];
                if (c == null || c.GetType().Name != "PlayMakerFSM") continue;
                PropertyInfo p = c.GetType().GetProperty("FsmName");
                if (p != null && (p.GetValue(c, null) as string) == name) return c;
            }
            return null;
        }

        private bool IsAsleep(GameObject go)
        {
            try { return IsAsleep(Fsm(go, "action_sleepingFSM")); }
            catch (Exception) { return false; }
        }

        private static PropertyInfo _stateName;

        private static bool IsAsleep(Component fsm)
        {
            if (fsm == null) return false;
            try
            {
                if (_stateName == null) _stateName = fsm.GetType().GetProperty("ActiveStateName");
                return _stateName != null && (_stateName.GetValue(fsm, null) as string) == "sleeping";
            }
            catch (Exception) { return false; }
        }

        /// mutantDayCycle.sleepBlocker is only ever set (by the search
        /// routines), never cleared: a pooled cannibal that once searched
        /// wakes at its next initWakeUp. A load starts a fresh pool.
        private bool ClearSleepBlocker(GameObject go)
        {
            if (go == null || _dayCycle == null || _sleepBlocker == null) return false;
            try
            {
                Component dc = go.GetComponentInChildren(_dayCycle);
                if (dc == null) return false;
                bool was = (bool)_sleepBlocker.GetValue(dc);
                _sleepBlocker.SetValue(dc, false);
                return was;
            }
            catch (Exception) { return false; }
        }

        private void InitWakeUp(GameObject go)
        {
            if (go == null || _dayCycle == null || _initWakeUp == null) return;
            try
            {
                Component dc = go.GetComponentInChildren(_dayCycle);
                if (dc != null) _initWakeUp.Invoke(dc, null);
            }
            catch (Exception) { }
        }

        /// The game's own choice again, with nothing in its way (it woke, which sets the blocker).
        private void SleepNow(GameObject go)
        {
            ClearSleepBlocker(go);
            InitWakeUp(go);
        }

        private bool PutToSleep(GameObject go, Vector3 at)
        {
            if (go == null || !go.activeInHierarchy || _switchToSleep == null) return false;
            SetSleepPos(go, at);
            try
            {
                Component follower = go.GetComponent(_follower);
                if (follower == null) return false;
                _switchToSleep.Invoke(follower, null);
                return true;
            }
            catch (Exception) { return false; }
        }

        private void SetSleepPos(GameObject go, Vector3 at)
        {
            try
            {
                Component fsm = Fsm(go, "action_sleepingFSM");
                if (fsm != null)
                {
                    object vars = fsm.GetType().GetProperty("FsmVariables").GetValue(fsm, null);
                    Array vectors = vars != null ? vars.GetType().GetProperty("Vector3Variables").GetValue(vars, null) as Array : null;
                    for (int i = 0; vectors != null && i < vectors.Length; i++)
                    {
                        object v = vectors.GetValue(i);
                        if (v == null || (v.GetType().GetProperty("Name").GetValue(v, null) as string) != "sleepPos") continue;
                        v.GetType().GetProperty("Value").SetValue(v, at, null);
                    }
                }
            }
            catch (Exception) { }
        }

        private void Place(MonoBehaviour host, Cannibal c, EnemyRecord r, Vector3 at)
        {
            Transform t = c.Go.transform;
            t.rotation = Quaternion.Euler(0f, r.Yaw, 0f);
            // Also at a spawner that is off (StartSpawn): the spawn's own routine still sets the place it rolled,
            // every frame for a second, and is likely the one seen (PlacesHeld, T-2280).
            if (host != null && host.gameObject.activeInHierarchy)
            {
                IEnumerator routine = _fixPosition.Invoke(host, new object[] { t, at }) as IEnumerator;
                if (routine != null) host.StartCoroutine(routine);
            }
            else t.position = at;
            PlacesHeld.Log = _log;
            PlacesHeld.Hold(c.Go, host, at, IsMember);
            WriteHealth(c.Setup, r.Health);
        }

        /// The ground under a captured position. The game's own spawn can
        /// stack a cannibal on another's head (a female 4.4 m up, seen live,
        /// v0.24.19); placed there, her sleepPos is in the air, she runs
        /// instead of sleeping and wakes her family. Other cannibals, the
        /// player and triggers are not ground. Only ever moves down.
        private static Vector3 Ground(Vector3 p)
        {
            Vector3 ground;
            Ground(p, out ground);
            return ground;
        }

        /// False when there is none within 30 m (`ground` is then the place itself).
        private static bool Ground(Vector3 p, out Vector3 ground)
        {
            ground = p;
            try
            {
                RaycastHit[] hits = Physics.RaycastAll(p + Vector3.up * 0.5f, Vector3.down, 30f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float best = float.MaxValue;
                Vector3 found = p;
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider col = hits[i].collider;
                    if (col == null || hits[i].distance >= best) continue;
                    Transform root = col.transform.root;
                    if (root.name.StartsWith("mutant_", StringComparison.Ordinal) || root.CompareTag("Player")) continue;
                    best = hits[i].distance;
                    found = hits[i].point;
                }
                if (found.y < p.y) ground = found;
                return best < float.MaxValue;
            }
            catch (Exception) { return false; }
        }

        // ------------------------------------------------------------------
        // v0.24.16 files: members only, typed by enemyType - move the
        // game's own respawned cannibals of that type.

        public string RestoreByType(List<string> entries)
        {
            if (entries == null) return "";
            if (!Bind() || _enemyTypeValue == null) return "positions: not bound (" + Status + ")";
            try
            {
                List<EnemyRecord> captured = new List<EnemyRecord>();
                for (int i = 0; i < entries.Count; i++)
                {
                    EnemyRecord r;
                    if (EnemyRecord.TryDecode(entries[i], out r)) captured.Add(r);
                }
                if (captured.Count == 0) return "positions: none captured";

                List<Cannibal> live = LiveCannibals();
                List<EnemyRecord.Live> keys = new List<EnemyRecord.Live>();
                Dictionary<MonoBehaviour, int> families = new Dictionary<MonoBehaviour, int>();
                for (int i = 0; i < live.Count; i++)
                {
                    int family;
                    if (live[i].Spawner == null) family = 1000 + i;
                    else if (!families.TryGetValue(live[i].Spawner, out family)) families[live[i].Spawner] = family = families.Count;
                    Component type = live[i].Go.GetComponent(_enemyType);
                    object t = null;
                    try { if (type != null) t = _enemyTypeValue.GetValue(type, null); } catch (Exception) { }
                    EnemyRecord.Live k;
                    k.Family = family;
                    k.Type = t != null ? t.ToString() : "?";
                    keys.Add(k);
                }

                int whole;
                int[] match = EnemyRecord.Match(captured, keys, out whole);
                int placed = 0;
                for (int i = 0; i < captured.Count; i++)
                {
                    if (match[i] < 0) continue;
                    Place(live[match[i]].Spawner, live[match[i]], captured[i], Ground(captured[i].Position));
                    placed++;
                }
                return "positions (by type, a v0.24.16 file): " + placed + " of " + captured.Count + " placed";
            }
            catch (Exception ex) { return "positions: failed (" + (ex.InnerException ?? ex).Message + ")"; }
        }
    }
}
