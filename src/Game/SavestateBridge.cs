using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Savestates through the game's own serializer (UnitySerializer's
    // LevelSerializer). Everything below is from IL - see game-notes
    // "Saving and loading".
    //
    // CAPTURE mirrors PlayerStats.OnSaveSlotSelectedRoutine step for step,
    // except the UI toggling and the slot writes:
    //   drop the glider -> force-unload greeble zones and the surface
    //   scene loaders, CheckInCave, UnloadUnusedAssets, GCCollect -> FakeParent
    //   .ReParent on inactive held items -> SerializeLevel -> undo the
    //   force-unload, wait 0.3 s, UnParent.
    // The game force-unloads only in MemorySafeSaveMode; savestates always
    // do (since v0.20.1), so streamed content is never in the save and an
    // in-place restore can unload, diff and reload it cleanly.
    // The game's routine ends in Checkpoint(), which writes the slot file
    // (and Steam Cloud). We call SerializeLevel(false) instead - the same
    // string Checkpoint would store - and keep it in our own file.
    //
    // RESTORE, two ways:
    //   in place - LevelSerializer.LoadNow(data, false, false, complete):
    //              no scene load. Recreates missing prefab objects and
    //              restores the rest - but its delete step only runs for a
    //              partial save (LevelData.rootObject set), NEVER for a
    //              full level, so objects built after the capture survived
    //              v0.20.0. We delete them first: every identifier whose Id
    //              is not in the save's StoredObjectNames, outside the
    //              player. Held items are stashed first (the inventory
    //              restore does not touch the hands). Streaming is
    //              force-unloaded around it exactly as around the capture.
    //   with load - LevelSerializer.LoadSavedLevel(data): what the game's
    //              Resume() does after reading the slot file - one scene
    //              load, not the two a menu load costs.
    //
    // PHASE 0: this is a probe. Every step logs what it did so the
    // author's test can decide which restore is worth building on.
    // ------------------------------------------------------------------
    public sealed class SavestateBridge
    {
        public sealed class Result
        {
            public bool Ok;
            public string Message = "";
            public string Data;
            public string Level = "";
            public string Difficulty = "";
            public string BaseDifficulty = "";
            public bool StreamingUnloaded;
            /// Time.realtimeSinceStartup when the level was serialized (a
            /// checkpoint state resumes its run's clock from that moment).
            public float SerializedAt = -1f;
            /// The frame's work, ms: the serialize alone and the whole
            /// capture's main-thread time (its frames, not the waits).
            public long SerializeMs;
            public long TotalMs;
            /// A lean checkpoint capture (PerfPatches.CheckpointCaptureLean):
            /// the level's bytes, Data still null - DataText(Bytes) builds
            /// it, on a worker thread.
            public byte[] Bytes;
            /// The serialize's frame: collections that ran in it, and its
            /// parts from the game's Progress event ("" if unknown).
            public int SerializeGcs;
            public string SerializeParts = "";
            /// A capture's ZoneMarks lines (Game/StreamedZones), null = not read.
            public List<string> CampZones;
        }

        /// The level text a savestate holds, from the level's bytes
        /// (Data/LevelText: the game wrapper's form). Thread-safe.
        public static string DataText(byte[] bytes)
        {
            return Data.LevelText.FromBytes(bytes);
        }

        /// The data's length in characters, built or not.
        public static int DataChars(Result r)
        {
            return Data.LevelText.Chars(r.Data, r.Bytes);
        }

        private const float LoadTimeout = 120f;

        private readonly ManualLogSource _log;
        private bool _resolved;

        public string Status { get; private set; }

        // LevelSerializer
        private MethodInfo _serializeLevel;      // static string SerializeLevel(bool urgent)
        // static byte[] SerializeLevel(bool urgent, string id): the level's
        // bytes alone - the string overload wraps it in UnloadUnusedAssets,
        // two or three GC.Collect and "NOCOMPRESSION" + base64 (source).
        private MethodInfo _serializeLevelBytes;
        // static event Action<string, float> Progress: ("Storing", share)
        // after each component's data is written (source) - the serialize's
        // timing by part.
        private EventInfo _progress;
        private static readonly StateGrowth Growth = new StateGrowth();
        private readonly SerializeTiming _timing = new SerializeTiming();
        private Action<string, float> _onProgress;
        private MethodInfo _loadNow;            // static void LoadNow(object, bool, bool, Action<LevelLoader>)
        private MethodInfo _loadSavedLevel;      // static LevelLoader LoadSavedLevel(string)
        private MethodInfo _resume;              // static void Resume()
        private PropertyInfo _isSuspended;
        private PropertyInfo _isDeserializing;
        private FieldInfo _playerName;
        private Type _levelLoaderType;

        // The slot's save (a Reload in place, Modules/DeathModule) - removed
        // with the Savestates tab in v0.24.106, back for the death reload.
        private MethodInfo _prefsGetString;      // PlayerPrefsFile.GetString(string, string, bool)
        private MethodInfo _deserializeEntry;    // UnitySerializer.Deserialize<SaveEntry>(byte[])
        private FieldInfo _entryData, _entryName, _entryLevel;
        private FieldInfo _memorySafe;           // PlayerPreferences.MemorySafeSaveMode

        // Level data, for the delete step
        private MethodInfo _deserializeLevelData; // UnitySerializer.Deserialize<LevelData>(byte[])
        private FieldInfo _storedObjectNames;     // LevelData.StoredObjectNames : List<StoredItem>
        private FieldInfo _storedItemName;        // StoredItem.Name
        private FieldInfo _storedItemGoName;      // StoredItem.GameObjectName
        private FieldInfo _storedItemParent;      // StoredItem.ParentName = the parent's identifier id
        private FieldInfo _storedItemClass;       // StoredItem.ClassId (prefabs only)
        private MethodInfo _decompress;           // CompressionHelper.Decompress(string) : byte[]

        // Build missions (the "GATHER LOGS 0/4" HUD). Craft_Structure adds
        // to BuildMission's static tally when a ghost is placed and takes it
        // back in SpawnBackIngredients when one is cancelled; deleting a
        // ghost skips that, so the HUD line stayed (author, v0.20.1).
        private Type _craftStructureType;
        private FieldInfo _requiredIngredients;   // List<BuildIngredients>
        private FieldInfo _presentIngredients;    // ReceipeIngredient[]
        private MethodInfo _addNeededToMission;   // static BuildMission.AddNeededToBuildMission(int, int, bool)

        // Weapon-upgrade receivers (feathers, teeth, glass) on the inventory's
        // item views: scene objects that hold each weapon's upgrades. Never
        // built after a capture, so never ours to delete - see DeleteUnsaved.
        private Type _upgradeReceiverType;

        // Hands
        private FieldInfo _inventory;             // LocalPlayer.Inventory
        private FieldInfo _inventoryGo;           // PlayerInventory._inventoryGO (root "INVENTORY")
        private MethodInfo _stashWeapon;          // PlayerInventory.StashEquipedWeapon(bool)
        private MethodInfo _stashLeftHand;        // PlayerInventory.StashLeftHand()

        // Held items (v0.24.1): what the hands held at capture is put back
        // after an in-place restore.
        private FieldInfo _equipmentSlots;        // PlayerInventory._equipmentSlots (InventoryItemView[])
        private FieldInfo _noEquipedItem;         // PlayerInventory._noEquipedItem - the "empty" view
        private FieldInfo _equipmentSlotsPrevious; // PlayerInventory._equipmentSlotsPrevious (InventoryItemView[])
        private FieldInfo _itemViewsCache;        // PlayerInventory._inventoryItemViewsCache (id -> views)
        private FieldInfo _viewItemId;            // InventoryItemView._itemId
        private MethodInfo _equipById;            // PlayerInventory.Equip(int, bool)
        private static MethodInfo _unequipSlot;   // PlayerInventory.UnequipItemAtSlot(slot, drop, stash, equipPrevious)
        private MethodInfo _isSlotLocked;         // PlayerInventory.IsSlotLocked(EquipmentSlot)
        private object _leftHandSlot;             // Item.EquipmentSlot.LeftHand
        private FieldInfo _lighterBusy;           // static LighterControler.IsBusy

        // Enemies (v0.24.5): the game's own enemy restart.
        private FieldInfo _mutantControler;       // static Scene.MutantControler
        private MethodInfo _startSetupFamilies;   // mutantController.startSetupFamilies()
        private FieldInfo _hordeActive;           // mutantController.hordeModeActive
        private FieldInfo _activeCannibals;       // mutantController.activeCannibals
        private FieldInfo _allWorldSpawns;        // mutantController.allWorldSpawns
        private FieldInfo _planeCrash;            // static Scene.PlaneCrash
        private FieldInfo _spawnedHull;           // PlaneCrashController.spawnedHullPrefab
        private MethodInfo _gotCleanReal;         // PlayerStats.GotCleanReal()
        private PropertyInfo _isBloody;           // PlayerStats.IsBloody
        private PropertyInfo _noEnemies;          // static Cheats.NoEnemies
        private FieldInfo _playerStats;           // static LocalPlayer.Stats
        private FieldInfo _delayedSpawnCheck;     // PlayerStats.delayedMutantSpawnCheck
        private Type _ragdollifyType;             // clsragdollify
        private FieldInfo _ragdollPrefab;         // clsragdollify.vargamragdoll (Transform prefab)
        private HashSet<string> _ragdollNames;    // "<prefab>(Clone)"

        // Identifiers
        private Type _uniqueIdType;
        private PropertyInfo _allIdentifiers;
        private PropertyInfo _uidId;
        private PropertyInfo _uidClassId;

        // GameSetup
        private MethodInfo _setInitType;
        private object _initContinue;
        private PropertyInfo _difficulty;
        private PropertyInfo _isCreative;
        private MethodInfo _setDifficulty;
        private Type _difficultyType;
        private MethodInfo _setGameType;
        private Type _gameTypeType;

        // Save-routine steps
        private FieldInfo _greebleManager;
        private MethodInfo _greebleForcedUnload;
        private MethodInfo _greebleCheckInCave;
        private FieldInfo _sceneLoaders;
        private MethodInfo _caveForcedUnload;
        private MethodInfo _caveCheckInCave;
        private MethodInfo _unloadUnused;
        private MethodInfo _gcCollect;
        private FieldInfo _itemSlots;
        private FieldInfo _available;
        private Type _fakeParentType;
        private FieldInfo _fakeParentTarget;     // FakeParent.target (the hand bone it belongs under)
        private MethodInfo _reParent;
        private MethodInfo _unParent;
        private PropertyInfo _inOverlook;
        private FieldInfo _finishGameLoad;

        // In-place restore bookkeeping.
        private bool _loadDone;
        private int _logNotFound;
        private int _logProblems;
        private readonly List<string> _logSamples = new List<string>();

        public SavestateBridge(ManualLogSource log)
        {
            _log = log;
            Status = "not resolved";
        }

        // ------------------------------------------------------------------
        public bool Resolve()
        {
            if (_resolved) return _serializeLevel != null;
            _resolved = true;

            BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            Type ls = GameBridge.FindGameType("LevelSerializer");
            _levelLoaderType = GameBridge.FindGameType("LevelLoader");
            if (ls != null)
            {
                _serializeLevel = ls.GetMethod("SerializeLevel", stat, null, new[] { typeof(bool) }, null);
                _serializeLevelBytes = ls.GetMethod("SerializeLevel", stat, null, new[] { typeof(bool), typeof(string) }, null);
                if (_serializeLevelBytes != null && _serializeLevelBytes.ReturnType != typeof(byte[])) _serializeLevelBytes = null;
                _progress = ls.GetEvent("Progress", stat);
                if (_progress != null && _progress.EventHandlerType != typeof(Action<string, float>)) _progress = null;
                _loadSavedLevel = ls.GetMethod("LoadSavedLevel", stat, null, new[] { typeof(string) }, null);
                _resume = ls.GetMethod("Resume", stat, null, Type.EmptyTypes, null);
                _isSuspended = ls.GetProperty("IsSuspended", stat);
                _isDeserializing = ls.GetProperty("IsDeserializing", stat);
                _playerName = ls.GetField("PlayerName", stat);

                if (_levelLoaderType != null)
                {
                    Type complete = typeof(Action<>).MakeGenericType(_levelLoaderType);
                    _loadNow = ls.GetMethod("LoadNow", stat, null,
                        new[] { typeof(object), typeof(bool), typeof(bool), complete }, null);
                }

                Type entry = ls.GetNestedType("SaveEntry", BindingFlags.Public | BindingFlags.NonPublic);
                if (entry != null)
                {
                    _entryData = entry.GetField("Data", inst);
                    _entryName = entry.GetField("Name", inst);
                    _entryLevel = entry.GetField("Level", inst);
                }

                Type levelData = ls.GetNestedType("LevelData", BindingFlags.Public | BindingFlags.NonPublic);
                Type storedItem = ls.GetNestedType("StoredItem", BindingFlags.Public | BindingFlags.NonPublic);
                if (levelData != null) _storedObjectNames = levelData.GetField("StoredObjectNames", inst);
                if (storedItem != null)
                {
                    _storedItemName = storedItem.GetField("Name", inst);
                    _storedItemGoName = storedItem.GetField("GameObjectName", inst);
                    _storedItemParent = storedItem.GetField("ParentName", inst);
                    _storedItemClass = storedItem.GetField("ClassId", inst);
                }

                Type us = GameBridge.FindGameType("Serialization.UnitySerializer");
                if (us != null)
                {
                    foreach (MethodInfo m in us.GetMethods(stat))
                    {
                        if (m.Name != "Deserialize" || !m.IsGenericMethodDefinition) continue;
                        ParameterInfo[] p = m.GetParameters();
                        if (p.Length == 1 && p[0].ParameterType == typeof(byte[]))
                        {
                            if (entry != null) _deserializeEntry = m.MakeGenericMethod(entry);
                            if (levelData != null) _deserializeLevelData = m.MakeGenericMethod(levelData);
                            break;
                        }
                    }
                }

                Type compression = GameBridge.FindGameType("CompressionHelper");
                if (compression != null)
                    _decompress = compression.GetMethod("Decompress", stat, null, new[] { typeof(string) }, null);
            }

            Type prefs = GameBridge.FindGameType("PlayerPrefsFile");
            if (prefs != null)
                _prefsGetString = prefs.GetMethod("GetString", stat, null,
                    new[] { typeof(string), typeof(string), typeof(bool) }, null);
            Type pp = GameBridge.FindGameType("PlayerPreferences");
            if (pp != null) _memorySafe = pp.GetField("MemorySafeSaveMode", stat);

            _uniqueIdType = GameBridge.FindGameType("UniqueIdentifier");
            if (_uniqueIdType != null)
            {
                _allIdentifiers = _uniqueIdType.GetProperty("AllIdentifiers", stat);
                _uidId = _uniqueIdType.GetProperty("Id", inst);
                _uidClassId = _uniqueIdType.GetProperty("ClassId", inst);
            }

            Type setup = GameBridge.FindGameType("TheForest.Utils.GameSetup");
            if (setup != null)
            {
                _difficulty = setup.GetProperty("Difficulty", stat);
                _isCreative = setup.GetProperty("IsCreativeGame", stat);
                PropertyInfo game = setup.GetProperty("Game", stat);
                if (game != null)
                {
                    _gameTypeType = game.PropertyType;
                    _setGameType = setup.GetMethod("SetGameType", stat, null, new[] { _gameTypeType }, null);
                }
                if (_difficulty != null)
                {
                    _difficultyType = _difficulty.PropertyType;
                    _setDifficulty = setup.GetMethod("SetDifficulty", stat, null, new[] { _difficultyType }, null);
                }

                PropertyInfo init = setup.GetProperty("Init", stat);
                if (init != null)
                {
                    _setInitType = setup.GetMethod("SetInitType", stat, null, new[] { init.PropertyType }, null);
                    try { _initContinue = Enum.Parse(init.PropertyType, "Continue"); }
                    catch (Exception) { _initContinue = null; }
                }
            }

            Type scene = GameBridge.FindGameType("TheForest.Utils.Scene");
            if (scene != null)
            {
                _greebleManager = scene.GetField("GreebleZonesManager", stat);
                _sceneLoaders = scene.GetField("SceneLoaders", stat);
                _finishGameLoad = scene.GetField("FinishGameLoad", stat);
            }

            Type greeble = GameBridge.FindGameType("GreebleZonesManager");
            if (greeble != null)
            {
                _greebleForcedUnload = greeble.GetMethod("ForcedUnload", inst, null, new[] { typeof(bool) }, null);
                _greebleCheckInCave = greeble.GetMethod("CheckInCave", inst, null, Type.EmptyTypes, null);
            }

            Type cave = GameBridge.FindGameType("TheForest.World.SceneUnloadInCave");
            if (cave != null)
            {
                _caveForcedUnload = cave.GetMethod("ForcedUnload", inst, null, new[] { typeof(bool) }, null);
                _caveCheckInCave = cave.GetMethod("CheckInCave", inst, null, Type.EmptyTypes, null);
            }

            Type res = GameBridge.FindGameType("TheForest.Utils.ResourcesHelper");
            if (res != null)
            {
                _unloadUnused = res.GetMethod("UnloadUnusedAssets", stat, null, Type.EmptyTypes, null);
                _gcCollect = res.GetMethod("GCCollect", stat, null, Type.EmptyTypes, null);
            }

            Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            if (local != null)
            {
                _itemSlots = local.GetField("ItemSlots", stat);
                _inOverlook = local.GetProperty("IsInOverlookArea", stat);
                _inventory = local.GetField("Inventory", stat);
                if (_inventory != null) _inventoryGo = _inventory.FieldType.GetField("_inventoryGO", inst);
            }

            _upgradeReceiverType = GameBridge.FindGameType("TheForest.Items.Craft.UpgradeViewReceiver");
            _craftStructureType = GameBridge.FindGameType("TheForest.Buildings.Creation.Craft_Structure");
            if (_craftStructureType != null)
            {
                _requiredIngredients = _craftStructureType.GetField("_requiredIngredients", inst);
                _presentIngredients = _craftStructureType.GetField("_presentIngredients", inst);
            }
            Type mission = GameBridge.FindGameType("TheForest.Buildings.Creation.BuildMission");
            if (mission != null)
                _addNeededToMission = mission.GetMethod("AddNeededToBuildMission", stat, null,
                    new[] { typeof(int), typeof(int), typeof(bool) }, null);

            Type inv = GameBridge.FindGameType("TheForest.Items.Inventory.PlayerInventory");
            if (inv != null)
            {
                _stashWeapon = inv.GetMethod("StashEquipedWeapon", inst, null, new[] { typeof(bool) }, null);
                _stashLeftHand = inv.GetMethod("StashLeftHand", inst, null, Type.EmptyTypes, null);
                _equipmentSlots = inv.GetField("_equipmentSlots", inst);
                _noEquipedItem = inv.GetField("_noEquipedItem", inst);
                _equipmentSlotsPrevious = inv.GetField("_equipmentSlotsPrevious", inst);
                _itemViewsCache = inv.GetField("_inventoryItemViewsCache", inst);
                _equipById = inv.GetMethod("Equip", inst, null, new[] { typeof(int), typeof(bool) }, null);
                _isSlotLocked = inv.GetMethod("IsSlotLocked", inst);
                if (_isSlotLocked != null)
                {
                    try { _leftHandSlot = Enum.Parse(_isSlotLocked.GetParameters()[0].ParameterType, "LeftHand"); }
                    catch (Exception) { _leftHandSlot = null; }
                }
            }
            Type view = GameBridge.FindGameType("TheForest.Items.Inventory.InventoryItemView");
            if (view != null) _viewItemId = view.GetField("_itemId", inst);
            Type lighter = GameBridge.FindGameType("TheForest.Items.Special.LighterControler");
            if (lighter != null) _lighterBusy = lighter.GetField("IsBusy", stat);

            Type sceneStatics = GameBridge.FindGameType("TheForest.Utils.Scene");
            if (sceneStatics != null) _mutantControler = sceneStatics.GetField("MutantControler", stat);
            Type mutants = GameBridge.FindGameType("mutantController");
            if (mutants != null)
            {
                _startSetupFamilies = mutants.GetMethod("startSetupFamilies", inst, null, Type.EmptyTypes, null);
                _hordeActive = mutants.GetField("hordeModeActive", inst);
                _activeCannibals = mutants.GetField("activeCannibals", inst);
                _allWorldSpawns = mutants.GetField("allWorldSpawns", inst);
            }
            if (sceneStatics != null) _planeCrash = sceneStatics.GetField("PlaneCrash", stat);
            Type planeCrash = GameBridge.FindGameType("PlaneCrashController");
            if (planeCrash != null) _spawnedHull = planeCrash.GetField("spawnedHullPrefab", inst);
            Type cheats = GameBridge.FindGameType("Cheats");
            if (cheats != null) _noEnemies = cheats.GetProperty("NoEnemies", stat);
            Type localPlayer = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            if (localPlayer != null) _playerStats = localPlayer.GetField("Stats", stat);
            Type playerStats = GameBridge.FindGameType("PlayerStats");
            if (playerStats != null)
            {
                _delayedSpawnCheck = playerStats.GetField("delayedMutantSpawnCheck", inst);
                _gotCleanReal = playerStats.GetMethod("GotCleanReal", inst, null, Type.EmptyTypes, null);
                _isBloody = playerStats.GetProperty("IsBloody", inst);
            }
            _ragdollifyType = GameBridge.FindGameType("clsragdollify");
            if (_ragdollifyType != null) _ragdollPrefab = _ragdollifyType.GetField("vargamragdoll", inst);

            Type slotType = GameBridge.FindGameType("itemConstrainToHand");
            if (slotType != null) _available = slotType.GetField("Available", inst);

            _fakeParentType = GameBridge.FindGameType("TheForest.Utils.FakeParent");
            if (_fakeParentType != null)
            {
                _reParent = _fakeParentType.GetMethod("ReParent", inst, null, Type.EmptyTypes, null);
                _unParent = _fakeParentType.GetMethod("UnParent", inst, null, Type.EmptyTypes, null);
                _fakeParentTarget = _fakeParentType.GetField("target", inst);
            }

            Status = "serialize:" + (_serializeLevel != null) +
                     " loadNow:" + (_loadNow != null) +
                     " loadSaved:" + (_loadSavedLevel != null) +
                     " resume:" + (_resume != null) +
                     " slotRead:" + (_prefsGetString != null && _deserializeEntry != null && _entryData != null) +
                     " diff:" + (_deserializeLevelData != null && _storedObjectNames != null && _storedItemName != null && _decompress != null) +
                     " stash:" + (_stashWeapon != null && _stashLeftHand != null) +
                     " held:" + (_equipmentSlots != null && _viewItemId != null && _equipById != null && _leftHandSlot != null && _lighterBusy != null) +
                     " enemies:" + (_mutantControler != null && _startSetupFamilies != null && _noEnemies != null) +
                     " bodies:" + (_ragdollPrefab != null) +
                     " respawnCheck:" + (_activeCannibals != null && _allWorldSpawns != null) +
                     " plane:" + (_planeCrash != null && _spawnedHull != null) +
                     " wash:" + (_gotCleanReal != null && _isBloody != null) +
                     " missions:" + (_requiredIngredients != null && _presentIngredients != null && _addNeededToMission != null) +
                     " streaming:" + (_greebleForcedUnload != null && _caveForcedUnload != null) +
                     " fakeParent:" + (_reParent != null && _fakeParentTarget != null) +
                     " init:" + (_setInitType != null && _initContinue != null);
            _log.LogInfo("Savestates bound. " + Status);
            return _serializeLevel != null;
        }

        // ------------------------------------------------------------------
        // State the panel shows.

        public bool IsDeserializing
        {
            get { return ReadBool(_isDeserializing); }
        }

        public bool GameLoadFinished
        {
            get
            {
                if (_finishGameLoad == null) return true;
                try { return (bool)_finishGameLoad.GetValue(null); }
                catch (Exception) { return true; }
            }
        }

        /// "Creative", the difficulty's name, or "" when unknown.
        public string CurrentDifficulty { get { return DifficultyName(); } }

        /// The level data in the current slot's save file (what
        /// LevelSerializer.Resume loads), or null with `error` set. `name`
        /// is its SaveEntry's (a difficulty or "Creative"), "" when unread.
        public string ReadSlotData(out string name, out string error)
        {
            name = "";
            error = null;
            if (!Resolve() || _prefsGetString == null || _deserializeEntry == null || _entryData == null)
            {
                error = "the slot reader is not bound";
                return null;
            }

            try
            {
                // Resume's own key: PlayerName + "__RESUME__", in the slot's
                // folder (PlayerPrefsFile reads GameSetup.Slot's).
                string key = (_playerName != null ? _playerName.GetValue(null) as string : "") + "__RESUME__";
                string b64 = _prefsGetString.Invoke(null, new object[] { key, "", true }) as string;
                if (string.IsNullOrEmpty(b64)) { error = "the slot has no save"; return null; }

                object entry = _deserializeEntry.Invoke(null, new object[] { Convert.FromBase64String(b64) });
                string data = entry != null ? _entryData.GetValue(entry) as string : null;
                if (entry != null && _entryName != null) name = _entryName.GetValue(entry) as string ?? "";
                if (string.IsNullOrEmpty(data)) error = "the save entry held no data";
                return data;
            }
            catch (Exception ex)
            {
                Exception inner = ex.InnerException ?? ex;
                error = "could not read the slot's save: " + inner.Message;
                return null;
            }
        }

        /// The current slot's save as the game keeps it (T-0469, a run
        /// preset): the `__RESUME__` file's text verbatim (what Resume
        /// reads), and its SaveEntry's Name (the mode: a difficulty or
        /// "Creative"), Level and Data. Null with `error` set when unread.
        public string ReadSlotSave(out string name, out string level, out string data, out string error)
        {
            name = level = data = null;
            error = null;
            if (!Resolve() || _prefsGetString == null || _deserializeEntry == null || _entryData == null || _entryName == null)
            {
                error = "the slot reader is not bound";
                return null;
            }
            try
            {
                string key = (_playerName != null ? _playerName.GetValue(null) as string : "") + "__RESUME__";
                string text = _prefsGetString.Invoke(null, new object[] { key, "", true }) as string;
                if (string.IsNullOrEmpty(text)) { error = "this game is not from a save slot - load the save from the title screen first"; return null; }
                object entry = _deserializeEntry.Invoke(null, new object[] { Convert.FromBase64String(text) });
                if (entry == null) { error = "the save entry did not read"; return null; }
                data = _entryData.GetValue(entry) as string;
                name = _entryName.GetValue(entry) as string ?? "";
                level = _entryLevel != null ? _entryLevel.GetValue(entry) as string ?? "" : "";
                if (string.IsNullOrEmpty(data)) { error = "the save entry held no data"; return null; }
                return text;
            }
            catch (Exception ex)
            {
                error = "could not read the slot's save: " + (ex.InnerException ?? ex).Message;
                return null;
            }
        }

        /// The save's endgame / cave flags (Data/SlotSaveFlags); false when
        /// they cannot be read.
        public bool ReadAreaFlags(string data, out bool inEndgame, out bool inCaves)
        {
            inEndgame = false;
            inCaves = false;
            try
            {
                byte[] bytes = ReadBytesOf(data) ?? LevelBytes(data);
                return bytes != null && ForestOverlay.Data.SlotSaveFlags.TryRead(bytes, out inEndgame, out inCaves);
            }
            catch (Exception) { return false; }
        }

        /// A slot save is made the game's way: streaming unloaded only in
        /// MemorySafeSaveMode.
        public bool MemorySafeSaveMode
        {
            get
            {
                if (!Resolve() || _memorySafe == null) return false;
                try { return (bool)_memorySafe.GetValue(null); }
                catch (Exception) { return false; }
            }
        }

        private byte[] LevelBytes(string data)
        {
            if (string.IsNullOrEmpty(data)) return null;
            if (data.StartsWith("NOCOMPRESSION", StringComparison.Ordinal)) return Convert.FromBase64String(data.Substring(13));
            if (_decompress != null) return _decompress.Invoke(null, new object[] { data }) as byte[];
            return null;
        }

        public int IdentifierCount
        {
            get
            {
                if (_allIdentifiers == null) return -1;
                try
                {
                    ICollection c = _allIdentifiers.GetValue(null, null) as ICollection;
                    return c != null ? c.Count : -1;
                }
                catch (Exception) { return -1; }
            }
        }

        // ------------------------------------------------------------------
        // CAPTURE. A coroutine because the game's routine spreads its steps
        // over frames (asset unload, GC, the 0.3 s before UnParent).
        public IEnumerator Capture(Action<Result> done)
        {
            return Capture(false, done);
        }

        /// `light` (a checkpoint state, taken mid-run): skips the game's
        /// save-time memory clean-up - UnloadUnusedAssets and a forced GC,
        /// the capture's longest frames, which only free memory - and keeps
        /// everything the data depends on (streaming unloaded as the game's
        /// save does, held items re-parented).
        /// `light` + PerfPatches.CheckpointCaptureLean (T-0072): the
        /// SerializeLevel(string) wrapper's own clean-up goes too (its
        /// UnloadUnusedAssets, a ~0.35 s frame after, and two or three
        /// GC.Collect, ~80 ms each), and so does the asset sweep the
        /// streaming unload queues (~0.35 s, 0.1 s later): the level's bytes
        /// are taken alone (Result.Bytes) and their text built on a worker.
        public IEnumerator Capture(bool light, Action<Result> done)
        {
            return WithSweepRelease(CaptureBody(light, done));
        }

        /// T-0509: a capture or restore that throws between opening the sweep
        /// window and releasing it must not leave it open (a cave's own sweep
        /// would be refused for up to 10 s).
        private static IEnumerator WithSweepRelease(IEnumerator body)
        {
            try
            {
                while (body.MoveNext()) yield return body.Current;
            }
            finally
            {
                if (PerfPatches.SweepWindow.IsOpen) PerfPatches.SweepWindow.Close();
            }
        }

        private IEnumerator CaptureBody(bool light, Action<Result> done)
        {
            Result r = new Result();

            if (!Resolve()) { r.Message = "LevelSerializer.SerializeLevel not found"; done(r); yield break; }
            if (IsDeserializing) { r.Message = "the game is loading"; done(r); yield break; }
            if (ReadBool(_inOverlook)) { r.Message = "the game refuses to save in the overlook area"; done(r); yield break; }

            bool lean = light && PerfPatches.CheckpointCaptureLean && _serializeLevelBytes != null;
            Stopwatch total = Stopwatch.StartNew();
            // Main-thread work only, the frames' cost (not the waits).
            Stopwatch work = Stopwatch.StartNew();
            WatchCost.From();

            // Only if they do go: a zone is hidden as it is read.
            if (_greebleForcedUnload != null && _caveForcedUnload != null) r.CampZones = StreamedZones.Take();
            WatchCost.Lap("camp zones read");
            bool unloaded = ForceUnloadStreaming(true, true, lean);
            work.Stop();
            WatchCost.Lap("streaming unload for the capture");
            yield return null;
            if (!light)
            {
                work.Start();
                // A slot's save may hold lists grown too long; not in a checkpoint's capture, in mid-run.
                PointLists.Mend(false, "before the capture");
                Call(_unloadUnused);
                work.Stop();
                yield return null;
                yield return null;
                work.Start();
                Call(_gcCollect);
                work.Stop();
                yield return null;
            }

            work.Start();
            ReParentHeld(true);
            work.Stop();
            yield return null;

            // The game's SaveGame defers a non-urgent save while serialization
            // is suspended; wait for it the same way rather than forcing it.
            float waitStart = Time.realtimeSinceStartup;
            while (ReadBool(_isSuspended) && Time.realtimeSinceStartup - waitStart < 5f)
                yield return null;

            work.Start();
            Stopwatch serialize = Stopwatch.StartNew();
            WatchCost.From();
            r.SerializedAt = Time.realtimeSinceStartup;
            RideTools.HeldGlider glider = null;
            try
            {
                if (ReadBool(_isSuspended))
                {
                    r.Message = "serialization stayed suspended for 5 s";
                }
                // Asked for before the door was, some frames ago (SavestateModule.CaptureTo asks too).
                else if (CaveDoorWalk.On)
                {
                    r.Message = Data.NoticeRules.InADoor;
                }
                else
                {
                    // The game's save drops a held glider into the world
                    // first (it is not saved in the hands). On this frame
                    // only, and taken back after: a capture in flight used
                    // to end the flight (RideModes, v0.24.201).
                    glider = RideTools.DropForSave();
                    // GameStats.OnSerializing would rewrite the slot's info (T-0214).
                    SlotInfoGuard.Capturing = true;
                    int gcs = GC.CollectionCount(0);
                    FoodKeeper.LendPots();
                    TimingOn(serialize);
                    try
                    {
                        if (lean) r.Bytes = _serializeLevelBytes.Invoke(null, new object[] { false, null }) as byte[];
                        else r.Data = _serializeLevel.Invoke(null, new object[] { false }) as string;
                    }
                    finally
                    {
                        SlotInfoGuard.Capturing = false;
                        FoodKeeper.TakeBackPots();
                        r.SerializeParts = TimingOff(serialize);
                        r.SerializeGcs = GC.CollectionCount(0) - gcs;
                    }
                    r.Ok = lean ? r.Bytes != null && r.Bytes.Length > 0 : !string.IsNullOrEmpty(r.Data);
                    if (!r.Ok) r.Message = "SerializeLevel returned nothing";
                }
            }
            catch (Exception ex)
            {
                Exception inner = ex.InnerException ?? ex;
                r.Message = "SerializeLevel threw: " + inner.GetType().Name + ": " + inner.Message;
                _log.LogWarning("Savestate capture: " + inner);
            }
            if (glider != null)
            {
                string back = RideTools.TakeBack(glider);
                if (back.Length > 0) _log.LogInfo("Savestate capture: glider dropped for the save, " + back + ".");
            }
            serialize.Stop();
            WatchCost.Lap("the own game written");

            r.Level = SceneManager.GetActiveScene().name;
            r.Difficulty = DifficultyName();
            r.BaseDifficulty = BaseDifficultyName();
            r.StreamingUnloaded = unloaded;

            // Undo, in the game's order.
            StreamedZones.Landed();
            if (unloaded)
            {
                ForceUnloadStreaming(false, false);
                work.Stop();
                WatchCost.Lap("streaming back after the capture");
                yield return new WaitForSeconds(0.3f);
                work.Start();
            }
            ReParentHeld(false);
            work.Stop();

            total.Stop();
            r.SerializeMs = serialize.ElapsedMilliseconds;
            r.TotalMs = work.ElapsedMilliseconds;
            if (r.Ok)
            {
                r.Message = "serialized in " + serialize.ElapsedMilliseconds + " ms (" +
                            (r.SerializeParts.Length > 0 ? r.SerializeParts + ", " : "") +
                            (r.SerializeGcs > 0 ? "GC x" + r.SerializeGcs + ", " : "") + "total " +
                            total.ElapsedMilliseconds + " ms, frames' work " + work.ElapsedMilliseconds + " ms" +
                            (lean ? ", lean: no memory clean-up, no asset sweep" : light ? ", light: no memory clean-up" : "") + "), " + Kb(DataChars(r)) +
                            ", streaming " + (unloaded ? "force-unloaded" : "unload FAILED (kept)") +
                            ", " + IdentifierCount + " identifiers";
                long before;
                if (Growth.Far(DataChars(r), out before))
                    _log.LogWarning("Savestate growth: this state is " + Kb(DataChars(r)) + ", the last one was " + Kb((int)before) + ". Right after a load of another save or spot that can be so; without one, something in the save is growing.");
            }
            done(r);
        }

        /// Restores and loads started this launch - in place, with a load,
        /// a slot load (Data/KeepLoaded: a cheap restart only while none ran
        /// since the restore it keeps, T-0212). The count lives in the run
        /// file (Game/SlotReload), which the death reload's slot load adds to.
        public static int Restores { get { return SlotReload.Restores; } }

        // ------------------------------------------------------------------
        // RESTORE IN PLACE - no scene load.
        /// `unloadStreaming` must match how the data was captured: true for
        /// savestates since v0.20.1, the header's value for older files, the
        /// game's MemorySafeSaveMode for a slot save. `keepRoot` (the
        /// player) is never deleted from.
        public IEnumerator RestoreInPlace(string data, bool unloadStreaming, Transform keepRoot, Action<Result> done)
        {
            return WithSweepRelease(RestoreInPlaceBody(data, unloadStreaming, keepRoot, done));
        }

        private ArmourShown _armour;

        private IEnumerator RestoreInPlaceBody(string data, bool unloadStreaming, Transform keepRoot, Action<Result> done)
        {
            Result r = new Result();

            if (!Resolve() || _loadNow == null) { r.Message = "LevelSerializer.LoadNow not found"; done(r); yield break; }
            if (IsDeserializing) { r.Message = "the game is already loading"; done(r); yield break; }
            SlotReload.CountRestore();
            EnsurePrefabs("Savestate restore (in place)");

            string diffError;
            List<SavedObject> saved;
            HashSet<string> stored = StoredNames(data, out diffError, out saved);
            RestoreGarbage.Mark("the save's ids read");

            string adoptNote = null;
            string foreign = stored != null ? AdoptPlayer(stored, saved, keepRoot, out adoptNote) : null;
            if (foreign != null) { r.Message = foreign; done(r); yield break; }
            RestoreGarbage.Mark("adopt");

            // From here the restore goes through: the load before it is over.
            LoadStep.RestoreStarting();
            _bagLoaded = null;
            LoadStep.BagLoaded = delegate(object loaded)
            {
                _bagLoaded = Bag(loaded);
                int[] ids = _slotIds != null ? _slotIds.GetValue(loaded) as int[] : null;
                _slotsLoaded = ids != null ? (int[])ids.Clone() : null;
                _handled.Clear();
                NoteHeld();
            };
            Action going = GoingThrough;
            GoingThrough = null;
            if (going != null) going();
            DropDelayedEquip();
            // An item on its way into the right hand is not in its slot yet
            // (Equip locks the slot until its coroutine ends): let it land,
            // or the hand reads empty and is not put away.
            float landing = Time.realtimeSinceStartup;
            while (SlotLocked(0) && Time.realtimeSinceStartup - landing < 0.5f) yield return null;

            // A hand that already holds what the capture held keeps it (the
            // lighter stays lit - author, QA 2026-09-27); only the other is
            // emptied. EquipCaptured equips what is missing after the load.
            // Not possible (a game update renamed a part): the game's step
            // comes 1.5 s on and hides both hands first, so both are emptied
            // here, and hands that match keep only by skipping that step.
            object bag = _inventory != null ? _inventory.GetValue(null) : null;
            if (bag != null) BindEquip(bag.GetType());
            bool skipStep = !EquipReady && HandsMatch(KeepHandsIfHeld);
            string handsNote = EquipReady ? StashChanged(KeepHandsIfHeld) : "";
            if (!EquipReady && !skipStep) StashHands();
            KeepHandsIfHeld = null;
            WatchCost.Lap("hands put away");

            // Putting the lighter away is an animated routine
            // (LighterControler.StashLighterRoutine): it locks the left-hand
            // slot and unequips at its end. Restoring meanwhile, the game's
            // re-equip found the slot locked and fell back to AddItem -
            // "CANNOT CARRY ANY MORE LIGHTERS" - and the routine then put
            // away the lighter the restore had just equipped (runner maks).
            float stashStart = Time.realtimeSinceStartup;
            while (HandsBusy() && Time.realtimeSinceStartup - stashStart < 2f) yield return null;
            float stashWait = Time.realtimeSinceStartup - stashStart;
            bool stashStuck = HandsBusy();
            // Cheesecake's log (v0.24.97): twice 2 s, cause unknown - say
            // what held the hands next time.
            if (stashStuck) _log.LogInfo("Savestate restore (in place): hands still busy after 2 s - " + HandsBusyWhy() +
                                         " | " + PlayerHold.Describe() + ".");
            RestoreGarbage.Mark("hands");

            int before = IdentifierCount;
            bool unloaded = false;
            if (unloadStreaming)
            {
                StreamedZones.Forget();
                unloaded = ForceUnloadStreaming(true, true, PerfPatches.RestoreSkipStreamingSweep);
                WatchCost.Lap("streaming unload for the load");
                // Greeble zones and scene unloads take a few frames.
                yield return new WaitForSeconds(0.25f);
            }
            RestoreGarbage.Mark("streaming unload");

            // LoadNow never deletes for a full-level save; do it here.
            List<string> deletedNames = new List<string>();
            int keptReceivers = 0, keptHeld = 0;
            _keptInventoryViews = 0;
            FoodKeeper.LoadBegins();
            LeaveSeatAgain();
            int deleted = stored != null ? DeleteUnsaved(stored, keepRoot, deletedNames, ref keptReceivers, ref keptHeld) : 0;
            // A blueprint given logs / sticks since the capture: deleted too,
            // so LoadNow builds it from the save (Game/BlueprintKeeper).
            string blueprints = BlueprintsAtCapture;
            BlueprintsAtCapture = null;
            int rebuilt = 0;
            if (stored != null)
            {
                List<GameObject> changed = BlueprintKeeper.Changed(blueprints, keepRoot);
                for (int i = 0; i < changed.Count; i++)
                {
                    CancelBuildMissions(changed[i]);
                    UnityEngine.Object.Destroy(changed[i]);
                    rebuilt++;
                }
            }
            // Food dried on its rack since the capture: the same (Game/FoodKeeper). Only what the save has and the loader can make.
            List<string> driedIds = new List<string>();
            List<GameObject> dried = FoodKeeper.DriedSince(driedIds);
            int redried = 0;
            for (int i = 0; stored != null && saved != null && i < dried.Count; i++)
            {
                string classId = null;
                for (int k = 0; k < saved.Count && classId == null; k++) if (saved[k].Id == driedIds[i]) classId = saved[k].ClassId ?? "";
                if (!stored.Contains(driedIds[i]) || !PrefabList.Has(classId)) continue;
                UnityEngine.Object.Destroy(dried[i]);
                redried++;
            }
            int spawnedThreshold = SpawnedThreshold;
            SpawnedThreshold = ForestOverlay.Data.SpawnMark.Unknown;
            string droppedLine = DroppedAtCapture;
            DroppedAtCapture = "";
            List<string> campZones = CampZonesAtCapture;
            CampZonesAtCapture = null;
            PickupKeeper.MirrorResult mirror = new PickupKeeper.MirrorResult();
            int spawned = 0;
            bool spawnedChecked = stored != null && spawnedThreshold != ForestOverlay.Data.SpawnMark.Unknown;
            if (spawnedChecked)
            {
                try { mirror = PickupKeeper.MirrorRoots(spawnedThreshold, keepRoot, droppedLine, SpawnedWorld); spawned = mirror.Items; }
                catch (Exception ex) { _log.LogWarning("Savestate restore: removing items made since the capture failed: " + ex.Message); }
            }
            Dictionary<int, int> spawnedCounts = mirror.ItemCounts;
            WatchCost.Lap("what the save lacks deleted");
            if (deleted + rebuilt + redried + spawned + mirror.Thrown + mirror.Moved + mirror.Remade > 0) yield return null;   // let Destroy land before the loader looks
            RestoreGarbage.Mark("delete step");

            // An effigy's pending self-destroy (T-0419): the load invokes it
            // again for the ones lit at the capture.
            FireKeeper.BeforeLoad();
            FoodKeeper.SweepPots();

            _loadDone = false;
            _logNotFound = 0;
            _logProblems = 0;
            _logSamples.Clear();
            Application.logMessageReceived += OnUnityLog;

            Stopwatch sw = Stopwatch.StartNew();
            bool started = false;
            string standing = "";
            PlayerKeep carriedNow = null;
            List<string> memory = null;
            string carriedNote = "";
            try
            {
                Delegate complete = null;
                try
                {
                    complete = Delegate.CreateDelegate(typeof(Action<>).MakeGenericType(_levelLoaderType), this,
                        GetType().GetMethod("OnLoadComplete", BindingFlags.Instance | BindingFlags.NonPublic));
                }
                catch (Exception) { complete = null; }

                // The bytes already read for the ids (StoredNames), else the
                // text as before - LoadNow takes either.
                byte[] bytes = ReadBytesOf(data);
                if (_armour == null) _armour = new ArmourShown(_log);
                _armour.Before();
                // The game's load sets the count to 0 and lifts the saved ones over it (IL): the models on the
                // shoulder and the carrying pose of now stayed, with no log counted (T-2512). Down its own way
                // first. With Logs in the inventory on none is in the arms.
                if (!LogStore.Active)
                {
                    carriedNow = new PlayerKeep();
                    if (carriedNow.TakeLogs()) { memory = PreviousHeld(); carriedNote = carriedNow.LogsDown(true); }
                    else carriedNow = null;
                }
                CarriedLogs.Arm(false);
                RackCopies.Before();
                Action before2 = BeforeLoad;
                BeforeLoad = null;
                if (before2 != null) before2();
                LeaveSeatAgain();
                standing = BlueprintKeeper.BeforeLoad(keepRoot);
                _loadNow.Invoke(null, new object[] { bytes != null ? (object)bytes : data, false, false, complete });
                started = true;
                RestoreGarbage.Mark("LoadNow");
            }
            catch (Exception ex)
            {
                Exception inner = ex.InnerException ?? ex;
                r.Message = "LoadNow threw: " + inner.GetType().Name + ": " + inner.Message;
                if (carriedNow != null) { carriedNow.LogsUp(); SetPreviousHeld(memory); }   // nothing was loaded: they are still his
                _log.LogWarning("Savestate restore (in place): " + inner);
            }

            if (started)
            {
                // Without a completion callback, fall back to watching the
                // serializer's own flag go up and come back down.
                bool sawDeserializing = false;
                while (!_loadDone && sw.Elapsed.TotalSeconds < LoadTimeout)
                {
                    bool d = IsDeserializing;
                    if (d) sawDeserializing = true;
                    else if (sawDeserializing) { _loadDone = true; break; }
                    yield return null;
                }
            }
            sw.Stop();
            Application.logMessageReceived -= OnUnityLog;
            RestoreGarbage.Mark("the loader's frames");
            // A building that stands is not cut back by the game (T-2648).
            if (_loadDone)
            {
                PointLists.Mend(true, "after the load in place");
                WatchCost.Lap("building lists cut");
                RackCopies.After();
                WatchCost.Lap("racks cleared");
            }
            else RackCopies.Forget();

            if (unloaded)
            {
                StreamedZones.Release(campZones);
                ForceUnloadStreaming(false, false);
                WatchCost.Lap("streaming back");
                yield return null;
                WatchCost.From();
            }

            // The build HUD's tally from the blueprints now standing.
            if (skipStep && _loadDone) handsNote = SkipGameReEquip();
            int armour = _loadDone ? _armour.After() : 0;
            string missions = _loadDone ? BlueprintKeeper.RecountMissions() : "";
            RestoreGarbage.Mark("streaming back + hands");

            if (started)
            {
                int after = IdentifierCount;
                r.Ok = _loadDone;
                StringBuilder sb = new StringBuilder();
                sb.Append(_loadDone ? "done in " : "TIMED OUT after ").Append(sw.ElapsedMilliseconds).Append(" ms");
                sb.Append(", identifiers ").Append(before).Append(" -> ").Append(after);
                if (stored == null) sb.Append(", delete step SKIPPED (").Append(diffError).Append(")");
                else
                {
                    sb.Append(", deleted ").Append(deleted).Append(" not in the save");
                    for (int i = 0; i < deletedNames.Count && i < 6; i++) sb.Append(i == 0 ? " (" : ", ").Append(deletedNames[i]);
                    if (deletedNames.Count > 0) sb.Append(deletedNames.Count > 6 ? ", ...)" : ")");
                    if (keptReceivers > 0) sb.Append(", kept ").Append(keptReceivers).Append(" weapon-upgrade receiver(s) the save lacks");
                    if (keptHeld > 0) sb.Append(", kept ").Append(keptHeld).Append(" held-item object(s) of the player the save lacks");
                    if (_keptInventoryViews > 0) sb.Append(", kept ").Append(_keptInventoryViews).Append(" inventory view object(s) the save lacks");
                    if (carriedNote.Length > 0) sb.Append(", carried before the load: ").Append(carriedNote);
                    if (armour > 0) sb.Append(", ").Append(armour).Append(" armour piece(s) of before the load taken off");
                    if (rebuilt > 0) sb.Append(", ").Append(rebuilt).Append(" blueprint(s) filled since rebuilt from the save");
                    if (standing.Length > 0) sb.Append(", ").Append(standing);
                    if (redried > 0) sb.Append(", ").Append(redried).Append(" piece(s) of food dried since made anew from the save");
                    if (spawnedChecked)
                    {
                        sb.Append(", removed ").Append(spawned).Append(" item(s) made since the capture");
                        bool first = true;
                        foreach (KeyValuePair<int, int> kv in spawnedCounts)
                        {
                            sb.Append(first ? " (" : ", ").Append(PickupKeeper.NameOf != null ? PickupKeeper.NameOf(kv.Key) : "item " + kv.Key).Append(" x").Append(kv.Value);
                            first = false;
                        }
                        if (!first) sb.Append(")");
                        if (mirror.Thrown > 0)
                        {
                            sb.Append(", removed ").Append(mirror.Thrown).Append(" thing(s) thrown since the capture");
                            first = true;
                            foreach (KeyValuePair<string, int> kv in mirror.ThrownCounts)
                            {
                                sb.Append(first ? " (" : ", ").Append(kv.Key).Append(" x").Append(kv.Value);
                                first = false;
                            }
                            if (!first) sb.Append(")");
                        }
                        if (mirror.Moved > 0) sb.Append(", moved ").Append(mirror.Moved).Append(" copy(ies) back to where they lay at the capture");
                        if (mirror.Remade > 0)
                        {
                            sb.Append(", re-made ").Append(mirror.Remade).Append(" copy(ies) gone since the capture");
                            first = true;
                            foreach (KeyValuePair<int, int> kv in mirror.RemadeCounts)
                            {
                                sb.Append(first ? " (" : ", ").Append(PickupKeeper.NameOf != null ? PickupKeeper.NameOf(kv.Key) : "item " + kv.Key).Append(" x").Append(kv.Value);
                                first = false;
                            }
                            if (!first) sb.Append(")");
                        }
                    }
                }
                sb.Append(", 'not found' ").Append(_logNotFound);
                sb.Append(", problems ").Append(_logProblems);
                sb.Append(", streaming ").Append(unloadStreaming ? (unloaded ? "force-unloaded" : "unload FAILED") : "kept");
                if (unloaded && _sweepsSkipped > 0) sb.Append(" (its asset clean-up skipped, ").Append(_sweepsSkipped).Append(")");
                if (stashWait > 0.05f || stashStuck)
                    sb.Append(", hands put away in ").Append((int)(stashWait * 1000f)).Append(" ms").Append(stashStuck ? " (STILL BUSY)" : "");
                if (adoptNote != null) sb.Append(", ").Append(adoptNote);
                if (handsNote.Length > 0) sb.Append(", ").Append(handsNote);
                if (missions.Length > 0) sb.Append(", ").Append(missions);
                for (int i = 0; i < _logSamples.Count; i++) sb.Append(" | ").Append(_logSamples[i]);
                r.Message = sb.ToString();
            }
            done(r);
        }

        // Signature matches Action<LevelLoader> by relaxed binding.
        private void OnLoadComplete(object loader)
        {
            _loadDone = true;
        }

        private void OnUnityLog(string condition, string stackTrace, LogType type)
        {
            if (condition == null) return;
            bool notFound = condition.StartsWith("Could not find") || condition.StartsWith("Not found");
            bool problem = condition.StartsWith("Problem ");
            if (!notFound && !problem) return;

            if (notFound) _logNotFound++;
            if (problem) _logProblems++;
            if (_logSamples.Count < 6) _logSamples.Add(condition.Length > 120 ? condition.Substring(0, 120) : condition);
        }

        // ------------------------------------------------------------------
        // RESTORE WITH A LOAD - the second half of the game's own load.
        /// `difficulty` is the file's mode name ("Creative" or a
        /// difficulty), `baseDifficulty` the difficulty under it ("" for
        /// files before v0.24.211). The game is switched to the file's mode.
        public string RestoreWithLoad(string data, string difficulty, string baseDifficulty)
        {
            if (!Resolve() || _loadSavedLevel == null) return "LevelSerializer.LoadSavedLevel not found";
            // A load inside a load leaves the physics step at the load's 9 s (T-1560).
            if (IsDeserializing || GameLoading.UnderWay) return "the game is already loading";
            SlotReload.CountRestore();
            CarriedLogs.Arm(true);

            string prep = PrepareContinue(difficulty, baseDifficulty);

            // From the title screen the menu's own load runs, with the
            // capture in place of the slot's save (Game/TitleLoad).
            if (PlayerRef.AtTitleScreen)
            {
                string title = TitleLoad.Start(data);
                return title == null ? null : title + (prep != null ? " (" + prep + ")" : "");
            }

            EnsurePrefabs("Savestate restore (load)");
            try
            {
                _loadSavedLevel.Invoke(null, new object[] { data });
                TreeViews.Forget();   // the look a Quick load just before had planned; this load plans its own
                return null;
            }
            catch (Exception ex)
            {
                Exception inner = ex.InnerException ?? ex;
                _log.LogWarning("Savestate restore (load): " + inner);
                return "LoadSavedLevel threw: " + inner.Message + (prep != null ? " (" + prep + ")" : "");
            }
        }

        // A menu load sets InitType Continue on the title screen; a game
        // that began as New would otherwise treat the reload as a new game.
        private string PrepareContinue(string difficulty, string baseDifficulty)
        {
            string note = null;
            try
            {
                if (_setInitType != null && _initContinue != null)
                    _setInitType.Invoke(null, new[] { _initContinue });
                else note = "InitType not set";
            }
            catch (Exception ex) { note = "InitType: " + ex.Message; }

            // The mode is not in the save: the load builds the game-mode
            // object of GameSetup.Game (LoadSave.Activation), which a menu
            // load sets from the slot. So the capture's mode is set here -
            // Creative <-> survival switches with the load (author,
            // 2026-10-02); a Mod game is left alone for a survival file.
            if (!string.IsNullOrEmpty(difficulty))
            {
                string mode = SwitchGameType(difficulty == "Creative");
                if (mode != null) note = mode;
            }

            // Resume() sets the difficulty from the save's name; LoadSavedLevel
            // does not. Its rule: Peaceful under Creative (also for files
            // whose basedifficulty says otherwise, or have none), else the
            // save's own. SetDifficulty publishes DifficultySet, which
            // refreshes GameSettings (damage, survival, animals); the load
            // sets up the enemies under it.
            string diff = ForestOverlay.Data.SavestateFile.LoadDifficultyOf(difficulty, baseDifficulty);
            if (!string.IsNullOrEmpty(diff) && _setDifficulty != null && _difficultyType != null)
            {
                string was = BaseDifficultyName();
                try
                {
                    _setDifficulty.Invoke(null, new[] { Enum.Parse(_difficultyType, diff) });
                    if (was != diff)
                        _log.LogInfo("Savestate restore (load): difficulty " + was + " -> " + diff + " for the load (the capture's" +
                                     (difficulty == "Creative" ? ", Peaceful under Creative as the game loads it" : "") + ").");
                }
                catch (Exception) { note = "difficulty '" + diff + "' not applied"; }
            }
            return note;
        }

        /// In a launch whose first game was New the game's prefab list is
        /// empty: a load in game hung, a Quick load could not rebuild what
        /// was destroyed since the capture (Game/PrefabList). Not at the
        /// title screen - the menu's load fills it there.
        private void EnsurePrefabs(string what)
        {
            string prefabs = PrefabList.Ensure();
            if (prefabs != null) _log.LogInfo(what + ": " + prefabs + ".");   // log: Savestate restore
        }

        /// Null when done or nothing to do, else why not.
        private string SwitchGameType(bool creative)
        {
            if (CurrentIsCreative == creative) return null;
            if (_setGameType == null || _gameTypeType == null) return "GameSetup.SetGameType not found - the mode stays";
            try
            {
                _setGameType.Invoke(null, new[] { Enum.Parse(_gameTypeType, creative ? "Creative" : "Standard") });
                _log.LogInfo("Savestate restore (load): game mode " + (creative ? "survival -> Creative" : "Creative -> survival") +
                             " for the load (the capture's mode).");
                return null;
            }
            catch (Exception ex) { return "game mode not switched: " + (ex.InnerException ?? ex).Message; }
        }

        // ------------------------------------------------------------------
        // The ids the save knows - LevelData.StoredObjectNames[i].Name, which
        // the loader compares against UniqueIdentifier.Id. The data is
        // "NOCOMPRESSION" + base64, or CompressionHelper's format.
        private HashSet<string> StoredNames(string data, out string error)
        {
            List<SavedObject> unused;
            return StoredNames(data, out error, out unused);
        }

        // The last save's level data, read (T-0202): a restart loop handed
        // the same data in every time, and each restore decompressed and
        // deserialized it twice - here for its ids, then in LoadNow - ~3.6 MB
        // of garbage each. Kept by content (strings are immutable; the same
        // file gives the same string, a slot's save an equal one). Callers
        // only read the set and the list. The decompressed bytes go to
        // LoadNow in place of the text: it decompresses the text into the
        // same bytes (LevelSerializer.LoadNow, IL) and only reads them
        // (UnitySerializer.Deserialize: a MemoryStream over the array).
        private string _readData;
        private byte[] _readBytes;
        private HashSet<string> _readNames;
        private List<SavedObject> _readObjects;

        private bool IsRead(string data)
        {
            if (!PerfPatches.RestoreKeepLastRead) { ForgetRead(); return false; }
            return ForestOverlay.Data.KeptRead.SameText(_readData, data);
        }

        private void ForgetRead()
        {
            _readData = null;
            _readBytes = null;
            _readNames = null;
            _readObjects = null;
        }

        /// The decompressed level data of `data` when it was read last, else null.
        private byte[] ReadBytesOf(string data)
        {
            return IsRead(data) ? _readBytes : null;
        }

        /// Dev (bridge, T-0202): the kept bytes still equal a fresh
        /// decompress of the kept data - the game did not change them.
        public string CheckKeptLevelData()
        {
            if (_readData == null || _readBytes == null) return "nothing kept";
            byte[] fresh = LevelBytes(_readData);
            if (fresh == null || fresh.Length != _readBytes.Length) return "DIFFERENT length";
            for (int i = 0; i < fresh.Length; i++)
                if (fresh[i] != _readBytes[i]) return "DIFFERENT at byte " + i;
            return "same (" + fresh.Length + " bytes)";
        }

        private HashSet<string> StoredNames(string data, out string error, out List<SavedObject> objects)
        {
            error = null;
            if (IsRead(data) && _readNames != null)
            {
                objects = _readObjects;
                return _readNames;
            }
            objects = new List<SavedObject>();
            if (_deserializeLevelData == null || _storedObjectNames == null || _storedItemName == null)
            {
                error = "level data reader not bound";
                return null;
            }

            try
            {
                byte[] bytes = LevelBytes(data);
                if (bytes == null) { error = "compressed data and no CompressionHelper"; return null; }

                object level = _deserializeLevelData.Invoke(null, new object[] { bytes });
                IList items = level != null ? _storedObjectNames.GetValue(level) as IList : null;
                if (items == null) { error = "no StoredObjectNames"; return null; }

                HashSet<string> names = new HashSet<string>();
                for (int i = 0; i < items.Count; i++)
                {
                    object it = items[i];
                    string n = it != null ? _storedItemName.GetValue(it) as string : null;
                    if (string.IsNullOrEmpty(n)) continue;
                    names.Add(n);

                    SavedObject o = new SavedObject();
                    o.Id = n;
                    o.GameObjectName = _storedItemGoName != null ? _storedItemGoName.GetValue(it) as string : null;
                    o.ParentId = _storedItemParent != null ? _storedItemParent.GetValue(it) as string : null;
                    o.ClassId = _storedItemClass != null ? _storedItemClass.GetValue(it) as string : null;
                    objects.Add(o);
                }
                if (PerfPatches.RestoreKeepLastRead)
                {
                    _readData = data;
                    _readBytes = bytes;
                    _readNames = names;
                    _readObjects = objects;
                }
                return names;
            }
            catch (Exception ex)
            {
                error = "could not read the level data: " + (ex.InnerException ?? ex).Message;
                return null;
            }
        }

        /// Makes the live player the save's player, so a savestate from
        /// ANOTHER save restores into it. Each game gives its player its own
        /// UniqueIdentifier id; in place, LoadNow could not find the saved
        /// one and instantiated it beside the live player - two players, two
        /// inventories (author, v0.22.0: a Hard start state in a Creative
        /// game). When the player is not in the save, EVERY live identifier
        /// the save lacks is given the id of the saved object with the same
        /// GameObject name, prefab class and parent id - shallowest first,
        /// so a child matches against its parent's NEW id - but only on a
        /// unique match, and never an id a live object holds. Returns null
        /// when the player is (now) in the save, or why the restore must
        /// not go ahead. No identifier = no verdict.
        public string AdoptPlayer(string data, Transform playerRoot, out string note)
        {
            note = null;
            string error;
            List<SavedObject> saved;
            HashSet<string> stored = StoredNames(data, out error, out saved);
            return stored != null ? AdoptPlayer(stored, saved, playerRoot, out note) : null;
        }

        private sealed class SavedObject
        {
            public string Id, GameObjectName, ParentId, ClassId;
        }

        private sealed class ByDepth : IComparer<KeyValuePair<int, Component>>
        {
            public int Compare(KeyValuePair<int, Component> a, KeyValuePair<int, Component> b) { return a.Key.CompareTo(b.Key); }
        }

        private string AdoptPlayer(HashSet<string> stored, List<SavedObject> saved, Transform playerRoot, out string note)
        {
            note = null;
            if (playerRoot == null || _uniqueIdType == null || _uidId == null || _allIdentifiers == null) return null;

            // The player's shallowest identifier says whose save this is.
            Component top = null;
            int topDepth = int.MaxValue;
            try
            {
                Component[] under = playerRoot.GetComponentsInChildren(_uniqueIdType, true);
                for (int i = 0; i < under.Length; i++)
                {
                    if (under[i] == null) continue;
                    int d = Depth(under[i].transform);
                    if (d < topDepth) { top = under[i]; topDepth = d; }
                }
            }
            catch (Exception) { return null; }
            if (top == null) return null;

            string topBefore = ReadString(_uidId, top);
            if (string.IsNullOrEmpty(topBefore) || stored.Contains(topBefore)) return null;   // this game's own state

            // Another save. Not only the player carries per-game ids: the
            // inventory's item views (Spear_Upgraded_Inv, CraftedBomb1...)
            // sit outside the player and were deleted and rebuilt from the
            // save as a SECOND inventory (author, v0.22.2). So every live
            // identifier the save lacks is matched, not just the player's.
            IList all;
            try { all = _allIdentifiers.GetValue(null, null) as IList; }
            catch (Exception) { return null; }
            if (all == null) return null;

            HashSet<string> live = new HashSet<string>();
            List<KeyValuePair<int, Component>> order = new List<KeyValuePair<int, Component>>();
            for (int i = 0; i < all.Count; i++)
            {
                Component u = all[i] as Component;
                if (u == null) continue;
                string id = ReadString(_uidId, u);
                if (string.IsNullOrEmpty(id)) continue;
                live.Add(id);
                if (!stored.Contains(id)) order.Add(new KeyValuePair<int, Component>(Depth(u.transform), u));
            }
            order.Sort(new ByDepth());

            Dictionary<string, List<SavedObject>> byName = new Dictionary<string, List<SavedObject>>();
            for (int s = 0; s < saved.Count; s++)
            {
                SavedObject o = saved[s];
                if (o.GameObjectName == null || live.Contains(o.Id)) continue;   // never give a live object's id away
                List<SavedObject> list;
                if (!byName.TryGetValue(o.GameObjectName, out list)) byName[o.GameObjectName] = list = new List<SavedObject>();
                list.Add(o);
            }

            HashSet<string> claimed = new HashSet<string>();
            HashSet<Component> done = new HashSet<Component>();
            int remapped = 0, unmatched = 0, playerUnmatched = 0;
            List<string> playerMisses = new List<string>();
            List<string> otherMisses = new List<string>();
            for (int i = 0; i < order.Count; i++)
            {
                Component u = order[i].Value;
                if (u == null || done.Contains(u)) continue;

                List<SavedObject> named;
                if (!byName.TryGetValue(u.gameObject.name, out named)) { Miss(u, top, playerRoot, ref unmatched, ref playerUnmatched, playerMisses, otherMisses, 0); continue; }

                Transform parent = u.transform.parent;
                Component parentUid = parent != null ? parent.GetComponent(_uniqueIdType) : null;
                string parentId = parentUid != null ? ReadString(_uidId, parentUid) : null;
                string classId = ReadString(_uidClassId, u);

                SavedObject match = null;
                int found = 0;
                for (int s = 0; s < named.Count; s++)
                {
                    SavedObject o = named[s];
                    if (claimed.Contains(o.Id)) continue;
                    if (!string.IsNullOrEmpty(o.ClassId) && !string.IsNullOrEmpty(classId) && o.ClassId != classId) continue;
                    if (u != top && (o.ParentId ?? "") != (parentId ?? "")) continue;
                    match = o;
                    found++;
                }

                if (found > 1)
                {
                    int paired = PairInOrder(u, top, named, parentId, classId, order, i, claimed, done);
                    if (paired > 0) { remapped += paired; continue; }
                }
                if (found != 1) { Miss(u, top, playerRoot, ref unmatched, ref playerUnmatched, playerMisses, otherMisses, found); continue; }
                try { _uidId.SetValue(u, match.Id, null); }
                catch (Exception) { Miss(u, top, playerRoot, ref unmatched, ref playerUnmatched, playerMisses, otherMisses, -1); continue; }
                claimed.Add(match.Id);
                remapped++;
            }

            string topAfter = ReadString(_uidId, top);
            if (!stored.Contains(topAfter))
            {
                _log.LogWarning("Savestate: refused - no saved object matches this game's player ('" +
                                top.gameObject.name + "' " + topBefore + ").");
                return "its player could not be matched to the one in this game (see the log)";
            }

            note = "from another save: " + remapped + " id(s) adopted, " + unmatched + " left (" +
                   playerUnmatched + " on the player)";
            StringBuilder sb = new StringBuilder("Savestate: " + note + " ('" + top.gameObject.name + "' " +
                                                 topBefore + " -> " + topAfter + ")");
            for (int i = 0; i < playerMisses.Count; i++) sb.Append(i == 0 ? "; player misses: " : ", ").Append(playerMisses[i]);
            for (int i = 0; i < otherMisses.Count; i++) sb.Append(i == 0 ? "; other misses: " : ", ").Append(otherMisses[i]);
            _log.LogInfo(sb.Append('.').ToString());   // log: Savestate
            return null;
        }

        // Identical siblings - same name, parent and class, e.g. the three
        // PassengerManifest objects on the player (author, v0.22.3: "3
        // candidates" each, so none matched). When the live group and the
        // saved group are the same size, pair them in order: live by
        // sibling index, saved in the order the save lists them. Copies
        // that alike are interchangeable, so the order barely matters.
        private int PairInOrder(Component first, Component top, List<SavedObject> named, string parentId, string classId,
                                List<KeyValuePair<int, Component>> order, int from,
                                HashSet<string> claimed, HashSet<Component> done)
        {
            List<Component> group = new List<Component>();
            for (int i = from; i < order.Count; i++)
            {
                Component c = order[i].Value;
                if (c == null || c == top || done.Contains(c)) continue;
                if (c.gameObject.name != first.gameObject.name || c.transform.parent != first.transform.parent) continue;
                if (ReadString(_uidClassId, c) != classId) continue;
                group.Add(c);
            }

            List<SavedObject> candidates = new List<SavedObject>();
            for (int s = 0; s < named.Count; s++)
            {
                SavedObject o = named[s];
                if (claimed.Contains(o.Id)) continue;
                if (!string.IsNullOrEmpty(o.ClassId) && !string.IsNullOrEmpty(classId) && o.ClassId != classId) continue;
                if ((o.ParentId ?? "") != (parentId ?? "")) continue;
                candidates.Add(o);
            }

            if (group.Count < 2 || group.Count != candidates.Count) return 0;

            group.Sort(delegate(Component a, Component b)
            {
                return a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex());
            });

            int n = 0;
            for (int k = 0; k < group.Count; k++)
            {
                try { _uidId.SetValue(group[k], candidates[k].Id, null); }
                catch (Exception) { continue; }
                claimed.Add(candidates[k].Id);
                done.Add(group[k]);
                n++;
            }
            return n;
        }

        // Unmatched objects: counted, and a few named - those on the player
        // are what could still come back doubled; the rest say why the
        // adoption missed (parent path and how many saved objects matched).
        private void Miss(Component u, Component top, Transform playerRoot, ref int unmatched, ref int playerUnmatched,
                          List<string> names, List<string> others, int candidates)
        {
            unmatched++;
            string why = candidates > 1 ? " (" + candidates + " candidates)" : candidates == 0 ? " (none)" : "";
            if (!u.transform.IsChildOf(playerRoot))
            {
                if (others.Count < 6) others.Add(Path(u.transform) + why);
                return;
            }
            playerUnmatched++;
            if (names.Count < 8) names.Add(u.gameObject.name + why);
        }

        private static int Depth(Transform t)
        {
            int d = 0;
            for (Transform p = t.parent; p != null; p = p.parent) d++;
            return d;
        }

        // Upgrade receivers are exempt. They are scene objects on the
        // inventory's weapon views (UpgradeViewReceiver: _currentUpgrades,
        // the implanted feathers/teeth/glass) and the game never removes
        // one - OnDeserialized destroys only a stand-in the loader built
        // (it has an EmptyObjectIdentifier). A savestate from another save
        // could not match their per-game ids, and v0.22.x deleted 51 of them
        // (author's log), which would leave the upgrade cog with nothing to
        // implant into until a real load. Unmatched, they keep this game's
        // upgrades; the save's own copies come back as stand-ins and destroy
        // themselves.
        // Held items are exempt too. A held model that is not in hand is
        // unparented to the scene root (FakeParent.UnParent: parent = null),
        // so it is outside the player while it waits. Its "collide" child
        // carries the weapon's weaponInfo; deleting it (v0.24.7, author:
        // every in-place restore of a cross-save state deleted ~20
        // "collide" objects) left the main hit trigger's
        // currentWeaponScript destroyed, and weaponInfo.OnTriggerEnter
        // returns at once when it is null: no chop, no hit, no panel -
        // and re-equipping could not help, because the script that links
        // the held weapon (setupHeldWeapon, on its OnEnable) was gone.
        // The inventory's views are exempt as well (runner Ruben, v0.24.134:
        // stuck in the inventory in the Megan fight). They sit under
        // PlayerInventory._inventoryGO, a scene root of its own ("INVENTORY",
        // parent null), not under the player, so a state from another save
        // deleted them (Bomb/CraftedBomb1..5, Weapons/Spear_Upgraded_Inv, ...).
        // Their items' lists in InventoryItemViewsCache were left empty, and
        // the crafting cog's close (CraftingCog.IngredientCleanUp ->
        // ToggleItemInventoryView) reads [0] of each: ArgumentOutOfRange, so
        // PlayerInventory.Close stopped before timeScale 1 - the inventory
        // could never close again, by Tab or by our F7.
        private int _keptInventoryViews;

        private Transform InventoryRoot()
        {
            try
            {
                object inv = _inventory != null ? _inventory.GetValue(null) : null;
                GameObject go = inv != null && _inventoryGo != null ? _inventoryGo.GetValue(inv) as GameObject : null;
                return go != null ? go.transform : null;
            }
            catch (Exception) { return null; }
        }

        // An E of the player can take the oar, crane, thrower or chair again while the load waits for the hands
        // or the streaming (T-2890). At the oar they are the raft's child: before the deletes, or they go with it.
        private void LeaveSeatAgain()
        {
            string seat = RideTools.LeaveSeat();
            if (seat.Length == 0) return;
            DropDelayedEquip();
            _log.LogInfo("Savestate restore (in place): right before the load: " + seat + ".");
        }

        private int DeleteUnsaved(HashSet<string> stored, Transform keepRoot, List<string> names, ref int keptReceivers, ref int keptHeld)
        {
            if (_allIdentifiers == null || _uidId == null) return 0;
            Transform inventoryRoot = InventoryRoot();

            IList all;
            try { all = _allIdentifiers.GetValue(null, null) as IList; }
            catch (Exception) { return 0; }
            if (all == null) return 0;

            // Copy first: Destroy -> OnDestroy removes from AllIdentifiers.
            Component[] snapshot = new Component[all.Count];
            for (int i = 0; i < all.Count; i++) snapshot[i] = all[i] as Component;

            int n = 0;
            for (int i = 0; i < snapshot.Length; i++)
            {
                Component u = snapshot[i];
                if (u == null) continue;
                if (keepRoot != null && u.transform.IsChildOf(keepRoot)) continue;
                if (keepRoot != null && keepRoot.IsChildOf(u.transform)) continue;      // it would take the player with it

                string id = ReadString(_uidId, u);
                if (string.IsNullOrEmpty(id) || stored.Contains(id)) continue;
                if (_upgradeReceiverType != null && u.GetComponent(_upgradeReceiverType) != null) { keptReceivers++; continue; }
                if (HeldByPlayer(u.transform, keepRoot)) { keptHeld++; continue; }
                if (inventoryRoot != null && u.transform.IsChildOf(inventoryRoot)) { _keptInventoryViews++; continue; }

                Transform parent = u.transform.parent;
                names.Add(parent != null ? parent.name + "/" + u.gameObject.name : u.gameObject.name);
                CancelBuildMissions(u.gameObject);
                UnityEngine.Object.Destroy(u.gameObject);
                n++;
            }
            return n;
        }

        // True when t, or an object above it, is a FakeParent whose hand
        // bone is under the player.
        private bool HeldByPlayer(Transform t, Transform keepRoot)
        {
            if (keepRoot == null || _fakeParentType == null || _fakeParentTarget == null) return false;
            for (Transform p = t; p != null; p = p.parent)
            {
                Component fp = p.GetComponent(_fakeParentType);
                if (fp == null) continue;
                Transform target = null;
                try { target = _fakeParentTarget.GetValue(fp) as Transform; }
                catch (Exception) { }
                if (target != null && target.IsChildOf(keepRoot)) return true;
            }
            return false;
        }

        // What Craft_Structure.SpawnBackIngredients does for the HUD, without
        // spawning the committed logs back into the world: for each
        // ingredient i with both entries set,
        //   BuildMission.AddNeededToBuildMission(required[i]._itemID,
        //       -(required[i]._amount - present[i]._amount), true)
        private void CancelBuildMissions(GameObject go)
        {
            if (_craftStructureType == null || _requiredIngredients == null ||
                _presentIngredients == null || _addNeededToMission == null) return;

            Component[] ghosts = go.GetComponentsInChildren(_craftStructureType, true);
            for (int g = 0; g < ghosts.Length; g++)
            {
                try
                {
                    IList required = _requiredIngredients.GetValue(ghosts[g]) as IList;
                    Array present = _presentIngredients.GetValue(ghosts[g]) as Array;
                    if (required == null || present == null) continue;

                    for (int i = 0; i < required.Count && i < present.Length; i++)
                    {
                        object req = required[i];
                        object have = present.GetValue(i);
                        if (req == null || have == null) continue;

                        int itemId = (int)IngredientField(req, "_itemID");
                        int remaining = (int)IngredientField(req, "_amount") - (int)IngredientField(have, "_amount");
                        _addNeededToMission.Invoke(null, new object[] { itemId, -remaining, true });
                    }
                }
                catch (Exception ex)
                {
                    _log.LogWarning("Savestate: could not clear the build mission for " + go.name + ": " +
                                    (ex.InnerException ?? ex).Message);
                }
            }
        }

        private static object IngredientField(object ingredient, string name)
        {
            // BuildIngredients derives from ReceipeIngredient; walk up for the field.
            for (Type t = ingredient.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f != null) return f.GetValue(ingredient);
            }
            throw new MissingFieldException(ingredient.GetType().Name, name);
        }

        /// Set before RestoreInPlace: the item ids the capture held. When the
        /// hands hold exactly those, they are kept through the restore.
        public List<int> KeepHandsIfHeld;

        /// Set before RestoreInPlace: called once it can no longer be
        /// refused, before it changes anything.
        public Action GoingThrough;

        /// Called once, in the frame the restore's load begins and right before it.
        public Action BeforeLoad;

        /// Set before RestoreInPlace: the file's `blueprints` header (null
        /// for an older file - nothing is rebuilt then).
        public string BlueprintsAtCapture;

        /// Set before RestoreInPlace: scene-root items made after this
        /// instance id are removed (Data/SpawnMark); int.MinValue = none.
        public int SpawnedThreshold = ForestOverlay.Data.SpawnMark.Unknown;
        /// The world the capture was made in (SpawnMark.WorldOf).
        public string SpawnedWorld = "";
        /// T-0416: the capture's `dropped` line (Data/DroppedPoses), for the next in-place restore.
        public string DroppedAtCapture = "";

        /// T-2856: the capture's `campzones` line, for the next in-place restore.
        public List<string> CampZonesAtCapture;

        /// A Keep loaded restart's (no load runs): what the hands hold and
        /// the player wears beside `wanted` goes into the bag, as before a
        /// Quick load. The note; "" when nothing was to do.
        public string EmptyChangedHands(List<int> wanted)
        {
            if (!Resolve()) return "";
            DropDelayedEquip();
            return StashChanged(wanted);
        }

        // Empties each hand that holds something the capture did not. The
        // lighter's own routine still running: both, as nothing is settled.
        private string StashChanged(List<int> wanted)
        {
            string worn = TakeOffWorn(wanted);
            if (wanted == null || HandsBusy()) { StashHands(); return worn; }
            bool right = HandPlan.PutAway(IdInSlot(0), wanted), left = HandPlan.PutAway(IdInSlot(1), wanted);
            try
            {
                object inv = _inventory != null ? _inventory.GetValue(null) : null;
                if (inv == null) return worn;
                if (right && _stashWeapon != null) _stashWeapon.Invoke(inv, new object[] { false });
                if (left && _stashLeftHand != null) _stashLeftHand.Invoke(inv, null);
            }
            catch (Exception ex) { _log.LogWarning("Savestate: stashing held items failed: " + (ex.InnerException ?? ex).Message); }
            string hands = right || left ? (right && left ? "both hands" : right ? "the right hand" : "the left hand") + " emptied for the capture's"
                 : wanted.Count > 0 ? "hands kept as captured" : "";
            return hands + (hands.Length > 0 && worn.Length > 0 ? ", " : "") + worn;
        }

        // What is worn, not held (the rebreather, on the chest). A Quick load keeps the player, and the
        // game's own step empties the hands alone (HideAllEquiped: slots 0 and 1, IL), so it stayed on at a
        // spot saved without it (T-1081). Put in the bag, no previous item equipped. "" when nothing came off.
        private string TakeOffWorn(List<int> ours) { return TakeOffWorn(ours, "taken off, not worn at the capture: "); }

        // `said` starts the note ("" when nothing came off).
        private string TakeOffWorn(List<int> ours, string said)
        {
            if (_unequipSlot == null) return "";
            try
            {
                object inv = Resolve() && _inventory != null ? _inventory.GetValue(null) : null;
                List<int> ids = SlotIds(inv);
                if (ids == null) return "";
                List<int> off = HandPlan.TakeOff(ids, ours);
                if (off.Count == 0) return "";
                Type slot = _unequipSlot.GetParameters()[0].ParameterType;
                string which = "";
                // The loaded bag may be full already: no "can't carry more".
                bool was = FullCapacityWatch.Equipping;
                FullCapacityWatch.Equipping = true;
                try
                {
                    for (int i = 0; i < off.Count; i++)
                    {
                        _unequipSlot.Invoke(inv, new object[] { Enum.ToObject(slot, off[i]), false, true, false });
                        which += (which.Length > 0 ? ", " : "") + "item " + ids[off[i]] + (IdInSlot(off[i]) == ids[off[i]] ? " still on" : "");
                    }
                }
                finally { FullCapacityWatch.Equipping = was; }
                return said + which;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Savestate: taking off what is worn failed: " + (ex.InnerException ?? ex).Message);
                return "";
            }
        }

        private bool HandsMatch(List<int> wanted)
        {
            if (wanted == null || wanted.Count == 0 || HandsBusy()) return false;
            List<int> now = HeldIds();
            return now.Count == wanted.Count && HoldsAll(now, wanted);
        }

        private string SkipGameReEquip()
        {
            try
            {
                object inv = _inventory != null ? _inventory.GetValue(null) : null;
                if (inv == null || _slotIds == null) return "hands kept, but the game's re-equip could not be skipped (no _equipmentSlotsIds)";
                _slotIds.SetValue(inv, null);
                return "hands kept as captured (the game's re-equip skipped)";
            }
            catch (Exception ex) { return "hands kept, skipping the game's re-equip failed: " + (ex.InnerException ?? ex).Message; }
        }

        /// The item id in one equipment slot now (0 right hand, 1 left); 0 = none.
        private int IdInSlot(int slot)
        {
            try
            {
                object inv = Resolve() && _inventory != null ? _inventory.GetValue(null) : null;
                Array slots = inv != null && _equipmentSlots != null ? _equipmentSlots.GetValue(inv) as Array : null;
                UnityEngine.Object v = slots != null && slot < slots.Length ? slots.GetValue(slot) as UnityEngine.Object : null;
                if (v == null || _viewItemId == null || (_noEquipedItem != null && ReferenceEquals(v, _noEquipedItem.GetValue(inv)))) return 0;
                return (int)_viewItemId.GetValue(v);
            }
            catch (Exception) { return 0; }
        }

        // The item id in every equipment slot now, 0 for none; null when they cannot be read.
        private List<int> SlotIds(object inv)
        {
            Array slots = inv != null && _equipmentSlots != null ? _equipmentSlots.GetValue(inv) as Array : null;
            if (slots == null) return null;
            List<int> ids = new List<int>();
            for (int i = 0; i < slots.Length; i++) ids.Add(IdInSlot(i));
            return ids;
        }

        /// The items in the two hand slots; null when they cannot be read.
        public List<int> HandsHeld()
        {
            if (!Resolve() || _equipmentSlots == null || _viewItemId == null || _inventory == null || _inventory.GetValue(null) == null) return null;
            List<int> hands = new List<int>();
            for (int slot = 0; slot < 2; slot++)
            {
                int id = IdInSlot(slot);
                if (id > 0 && !hands.Contains(id)) hands.Add(id);
            }
            return hands;
        }

        /// HandsHeld plus what is worn (chest, feet: the rebreather, the warm suit), for the
        /// put-back after a replay (T-1141); null when the hands cannot be read.
        public List<int> HeldAndWorn()
        {
            List<int> ids = HandsHeld();
            if (ids == null) return null;
            try
            {
                Array slots = _equipmentSlots.GetValue(_inventory.GetValue(null)) as Array;
                for (int i = HandPlan.FirstWorn; slots != null && i < slots.Length; i++)
                {
                    int id = IdInSlot(i);
                    if (id > 0 && !ids.Contains(id)) ids.Add(id);
                }
            }
            catch (Exception) { }
            return ids;
        }

        /// After a replay: the hands as they were at WATCH (the replay's
        /// restore left the start's). What they hold beside `wanted` is put
        /// away, then `wanted` is equipped from the bag (Equip(id, false), as
        /// ReEquip); an item the start's inventory lacks is refused and not
        /// added. `done` gets the log note; never called once `stale`.
        /// `beforeEquip` (may be null): run once the hands are emptied, before they are filled - the
        /// replay sets the watcher's item counts back there (T-1350); its note goes into `done`'s. It is told
        /// whether anything is put on after it: no log may be carried then (T-2510).
        /// `afterEquip` (may be null): run once the hands are filled and free (the watcher's carried
        /// logs are lifted there, T-1351); not run when the put-away failed, as `beforeEquip`. What was on and the
        /// first log put away again (the lighter) is put on once more.
        public IEnumerator HandsBack(List<int> wanted, Func<int, string> nameOf, Func<bool> stale, Action<string> done, Func<bool, string> beforeEquip = null, Func<string> afterEquip = null)
        {
            yield return new WaitForSecondsRealtime(0.3f);
            // the restore's own equip first: it ends within a few seconds of the start (T-1142)
            while (HandPlan.EquipWait(_equipping, Time.realtimeSinceStartup - _equippingSince)) { yield return null; if (stale()) yield break; }
            float start = Time.realtimeSinceStartup;
            while (HandsBusy() && Time.realtimeSinceStartup - start < 2f) yield return null;
            if (stale()) yield break;

            object inv = Resolve() && _inventory != null ? _inventory.GetValue(null) : null;
            if (inv == null || _equipById == null || _stashWeapon == null || _stashLeftHand == null)
            {
                done("not bound");
                yield break;
            }
            BindEquip(inv.GetType());   // TakeOffWorn's call (bound by the restore's equip as a rule)
            bool right = HandPlan.PutAway(IdInSlot(0), wanted), left = HandPlan.PutAway(IdInSlot(1), wanted);
            string error = null;
            DropDelayedEquip();
            try
            {
                FullCapacityWatch.Equipping = true;
                if (right) _stashWeapon.Invoke(inv, new object[] { false });
                if (left) _stashLeftHand.Invoke(inv, null);
            }
            catch (Exception ex) { error = (ex.InnerException ?? ex).Message; }
            finally { FullCapacityWatch.Equipping = false; }
            // what is worn beside `wanted` goes too: the start's suit or rebreather, not on at WATCH (T-1141)
            string worn = error == null ? TakeOffWorn(wanted, "taken off, not worn at WATCH: ") : "";

            // The lighter's put-away is animated and locks the left hand.
            start = Time.realtimeSinceStartup;
            while (HandsBusy() && Time.realtimeSinceStartup - start < 3f) yield return null;
            if (stale()) yield break;
            List<HandPlan.Step> steps = HandPlan.Build(null, wanted, HeldIds());
            bool ready = error == null;   // from here on the watcher's logs may be down: `afterEquip` lifts them, whatever an Equip does
            string bag = beforeEquip != null && ready ? beforeEquip(steps.Count > 0) : "";

            bool[] equipped = new bool[steps.Count];
            start = Time.realtimeSinceStartup;
            while (ready && error == null)
            {
                if (EquipOnce(inv, steps, equipped, ref error) || Time.realtimeSinceStartup - start >= 2f) break;
                yield return new WaitForSecondsRealtime(0.1f);
                if (stale()) yield break;
            }

            StringBuilder sb = new StringBuilder(right || left ? (right && left ? "both hands emptied" : right ? "the right hand emptied" : "the left hand emptied") : "nothing put away");
            if (worn.Length > 0) sb.Append(", ").Append(worn);
            if (bag.Length > 0) sb.Append(", ").Append(bag);
            for (int i = 0; i < steps.Count; i++) sb.Append(", ").Append(nameOf(steps[i].Id)).Append(equipped[i] ? " (equipped)" : " (Equip refused)");
            if (afterEquip != null && ready)
            {
                start = Time.realtimeSinceStartup;
                while (HandsBusy() && Time.realtimeSinceStartup - start < 3f) yield return null;
                if (stale()) yield break;
                bool on = wanted != null && HoldsAll(HeldIds(), wanted);
                string after = afterEquip();
                if (after.Length > 0) sb.Append(", ").Append(after);
                start = Time.realtimeSinceStartup;
                while (HandsBusy() && Time.realtimeSinceStartup - start < 3f) yield return null;
                if (stale()) yield break;
                if (on && !HoldsAll(HeldIds(), wanted))
                {
                    steps = HandPlan.Build(null, wanted, HeldIds());
                    equipped = new bool[steps.Count];
                    EquipOnce(inv, steps, equipped, ref error);
                    for (int i = 0; i < steps.Count; i++) sb.Append(", ").Append(nameOf(steps[i].Id)).Append(equipped[i] ? " (put away by the logs, equipped again)" : " (put away by the logs)");
                }
            }
            if (error != null) sb.Append(" | failed: ").Append(error);
            done(sb.ToString());
        }

        // Equips from the bag what is not `equipped` yet; true once all are.
        private bool EquipOnce(object inv, List<HandPlan.Step> steps, bool[] equipped, ref string error)
        {
            bool all = true;
            try
            {
                for (int i = 0; i < steps.Count; i++)
                {
                    if (!equipped[i]) equipped[i] = (bool)_equipById.Invoke(inv, new object[] { steps[i].Id, false });
                    all &= equipped[i];
                }
            }
            catch (Exception ex) { error = (ex.InnerException ?? ex).Message; }
            return all;
        }

        // The inventory restore rewrites the bag but not the hands: a stick
        // held during the restore survived it (author, v0.20.0).
        private void StashHands()
        {
            try
            {
                object inv = _inventory != null ? _inventory.GetValue(null) : null;
                if (inv == null) return;
                if (_stashWeapon != null) _stashWeapon.Invoke(inv, new object[] { false });
                if (_stashLeftHand != null) _stashLeftHand.Invoke(inv, null);
            }
            catch (Exception ex)
            {
                _log.LogWarning("Savestate: stashing held items failed: " + (ex.InnerException ?? ex).Message);
            }
        }

        private static bool HoldsAll(List<int> held, List<int> wanted)
        {
            for (int i = 0; i < wanted.Count; i++)
                if (!held.Contains(wanted[i])) return false;
            return true;
        }

        private string HandsBusyWhy()
        {
            try
            {
                if (_lighterBusy != null && (bool)_lighterBusy.GetValue(null)) return "the lighter's own routine running (LighterControler.IsBusy)";
                return "the left-hand slot locked by the game";
            }
            catch (Exception ex) { return "unknown (" + ex.Message + ")"; }
        }

        private bool SlotLocked(int slot)
        {
            try
            {
                object inv = _inventory != null ? _inventory.GetValue(null) : null;
                if (inv == null || _isSlotLocked == null) return false;
                return (bool)_isSlotLocked.Invoke(inv, new[] { Enum.ToObject(_isSlotLocked.GetParameters()[0].ParameterType, slot) });
            }
            catch (Exception) { return false; }
        }

        private bool HandsBusy()
        {
            try
            {
                if (_lighterBusy != null && (bool)_lighterBusy.GetValue(null)) return true;
                object inv = _inventory != null ? _inventory.GetValue(null) : null;
                if (inv == null || _isSlotLocked == null || _leftHandSlot == null) return false;
                return (bool)_isSlotLocked.Invoke(inv, new[] { _leftHandSlot });
            }
            catch (Exception) { return false; }
        }

        /// Item ids in the equipment slots now (hands first), read from the
        /// live slots - `_equipmentSlotsIds` is only filled when the game
        /// saves (PlayerInventory.OnSerializing), from these same views.
        public List<int> HeldIds()
        {
            List<int> ids = new List<int>();
            if (!Resolve() || _equipmentSlots == null || _viewItemId == null) return ids;
            try
            {
                object inv = _inventory != null ? _inventory.GetValue(null) : null;
                Array slots = inv != null ? _equipmentSlots.GetValue(inv) as Array : null;
                if (slots == null) return ids;
                object none = _noEquipedItem != null ? _noEquipedItem.GetValue(inv) : null;

                for (int i = 0; i < slots.Length; i++)
                {
                    UnityEngine.Object v = slots.GetValue(i) as UnityEngine.Object;
                    if (v == null || ReferenceEquals(v, none)) continue;
                    int id = (int)_viewItemId.GetValue(v);
                    if (id > 0 && !ids.Contains(id)) ids.Add(id);
                }
            }
            catch (Exception ex) { _log.LogWarning("Savestate: reading held items failed: " + ex.Message); }
            return ids;
        }

        /// The inventory's "previously equipped" memory, "slot:itemId" per
        /// slot that holds one. A cutscene's HideAllEquiped writes the held
        /// weapon there (MemorizeItem) and its ShowAllEquiped re-equips it
        /// (EquipPreviousWeapon / EquipPreviousUtility); the save does not
        /// hold it, so a restored Megan cutscene ended empty-handed (maks,
        /// v0.24.25: "spear not pulled out").
        public List<string> PreviousHeld()
        {
            List<string> list = new List<string>();
            if (!Resolve() || _equipmentSlotsPrevious == null || _viewItemId == null) return list;
            try
            {
                object inv = _inventory != null ? _inventory.GetValue(null) : null;
                Array slots = inv != null ? _equipmentSlotsPrevious.GetValue(inv) as Array : null;
                if (slots == null) return list;
                object none = _noEquipedItem != null ? _noEquipedItem.GetValue(inv) : null;
                for (int i = 0; i < slots.Length; i++)
                {
                    UnityEngine.Object v = slots.GetValue(i) as UnityEngine.Object;
                    if (v == null || ReferenceEquals(v, none)) continue;
                    int id = (int)_viewItemId.GetValue(v);
                    if (id > 0) list.Add(i.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" +
                                         id.ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
            }
            catch (Exception ex) { _log.LogWarning("Savestate: reading the previously equipped items failed: " + ex.Message); }
            return list;
        }

        /// Writes PreviousHeld() entries back; returns how many slots were set.
        public int SetPreviousHeld(List<string> entries)
        {
            if (entries == null || entries.Count == 0) return 0;
            if (!Resolve() || _equipmentSlotsPrevious == null || _itemViewsCache == null) return 0;
            int n = 0;
            try
            {
                object inv = _inventory != null ? _inventory.GetValue(null) : null;
                Array slots = inv != null ? _equipmentSlotsPrevious.GetValue(inv) as Array : null;
                IDictionary cache = inv != null ? _itemViewsCache.GetValue(inv) as IDictionary : null;
                if (slots == null || cache == null) return 0;
                for (int k = 0; k < entries.Count; k++)
                {
                    string[] parts = entries[k].Split(':');
                    int slot, id;
                    if (parts.Length != 2 || !int.TryParse(parts[0], out slot) || !int.TryParse(parts[1], out id)) continue;
                    if (slot < 0 || slot >= slots.Length || !cache.Contains(id)) continue;
                    IList views = cache[id] as IList;
                    if (views == null || views.Count == 0 || (views[0] as UnityEngine.Object) == null) continue;
                    slots.SetValue(views[0], slot);
                    n++;
                }
            }
            catch (Exception ex) { _log.LogWarning("Savestate: writing the previously equipped items failed: " + ex.Message); }
            return n;
        }

        /// After an in-place restore: equips each item held at capture that
        /// is not held now, the way the game's own load does
        /// (PlayerInventory.OnDeserialized: Equip(id, ...)). A short wait
        /// first, so the restore's own OnDeserialized routines have run, then
        /// up to 2 s for the game's own equip: it lands later than 0.3 s, and
        /// v0.24.1-0.24.9 called Equip meanwhile and logged "Equip refused"
        /// for items that came back anyway (author's log). `done` gets one
        /// line for the log.
        public IEnumerator ReEquip(List<int> wanted, Func<int, string> nameOf, Func<bool> stale, Action<string> done)
        {
            return Equipping(ReEquipSteps(wanted, nameOf, stale, done));
        }

        private IEnumerator ReEquipSteps(List<int> wanted, Func<int, string> nameOf, Func<bool> stale, Action<string> done)
        {
            yield return new WaitForSecondsRealtime(0.3f);

            float start = Time.realtimeSinceStartup;
            while (HandsBusy() && Time.realtimeSinceStartup - start < 2f) yield return null;

            List<int> first = HeldIds();
            List<int> now = first;
            start = Time.realtimeSinceStartup;
            while (!HoldsAll(now, wanted) && Time.realtimeSinceStartup - start < 2f)
            {
                yield return new WaitForSecondsRealtime(0.1f);
                now = HeldIds();
            }
            if (stale()) yield break;

            StringBuilder sb = new StringBuilder("held at capture:");
            try
            {
                object inv = _inventory != null ? _inventory.GetValue(null) : null;
                for (int i = 0; i < wanted.Count; i++)
                {
                    int id = wanted[i];
                    sb.Append(i == 0 ? " " : ", ").Append(nameOf(id));
                    if (first.Contains(id)) { sb.Append(" (held)"); continue; }
                    if (now.Contains(id)) { sb.Append(" (re-equipped by the game)"); continue; }
                    if (inv == null || _equipById == null) { sb.Append(" (cannot equip: not bound)"); continue; }

                    bool ok = (bool)_equipById.Invoke(inv, new object[] { id, false });
                    sb.Append(ok ? " (re-equipped)" : " (Equip refused)");
                }
            }
            catch (Exception ex)
            {
                sb.Append(" | re-equip failed: ").Append((ex.InnerException ?? ex).Message);
            }
            done(sb.ToString());
        }

        // ---- T-1047: the captured items back the moment the load ends -----

        private static bool _equipBound;
        private static FieldInfo _slotIds;               // PlayerInventory._equipmentSlotsIds
        private static MethodInfo _unlockSlot;           // PlayerInventory.UnlockEquipmentSlot(EquipmentSlot)
        private static MethodInfo _equipView;            // PlayerInventory.Equip(InventoryItemView, bool)
        private static MethodInfo _amountOf;             // PlayerInventory.AmountOf(int, bool)
        private static MethodInfo _removeItem;           // PlayerInventory.RemoveItem(int, int, bool, bool)
        private static FieldInfo _possessed, _possessedId, _possessedAmount;   // PlayerInventory._possessedItems, InventoryItem._itemId, _amount
        private static MethodInfo _addItem;              // PlayerInventory.AddItem(int, int, bool, bool, ItemProperties)
        private static MethodInfo _applyEffects;         // ItemUtils.ApplyEffectsToStats(StatEffect[], bool, int)
        private static PropertyInfo _viewItem;           // InventoryItemView.ItemCache
        private static FieldInfo _equipedEffect;         // Item._equipedStatEffect
        private const int SpecialItemType = 128;         // Item.Types the step tests for (IL)
        private static FieldInfo _specialItems;          // PlayerInventory._specialItems
        private static MethodInfo _itemById;             // ItemDatabase.ItemById(int)
        private static MethodInfo _matchType;            // Item.MatchType(Types)
        private static FieldInfo _animControl, _carry;   // LocalPlayer.AnimControl, playerAnimatorControl.carry
        private static MethodInfo _dropBody;             // playerAnimatorControl.DropBody()

        private static bool EquipReady
        {
            get
            {
                return _slotIds != null && _unlockSlot != null && _equipView != null && _applyEffects != null &&
                       _viewItem != null && _equipedEffect != null;
            }
        }

        private void BindEquip(Type inv)
        {
            if (_equipBound) return;
            _equipBound = true;
            string failed = "";
            try { BindEquipMembers(inv); }
            catch (Exception ex) { failed = ", " + ex.GetType().Name + ": " + ex.Message; }
            if (!EquipReady)
                _log.LogWarning("Savestate: the game's equip step is only partly found (slots " + (_slotIds != null) + ", unlock " + (_unlockSlot != null) +
                                ", view " + (_equipView != null) + ", effects " + (_applyEffects != null && _viewItem != null && _equipedEffect != null) +
                                ")" + failed + " - held items come back as the game brings them.");
            else if (failed.Length > 0) _log.LogWarning("Savestate: the game's equip step is found, but not all of its extras" + failed + ".");
            if (_unequipSlot == null)
                _log.LogWarning("Savestate: the game's take-off step (UnequipItemAtSlot) is not found - what is worn stays on through a Quick load.");
        }

        private static void BindEquipMembers(Type inv)
        {
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            _slotIds = inv.GetField("_equipmentSlotsIds", inst);
            _unlockSlot = MethodPick.Find(inv, inst, "UnlockEquipmentSlot", "EquipmentSlot");
            _unequipSlot = MethodPick.Find(inv, inst, "UnequipItemAtSlot", "EquipmentSlot", "Boolean", "Boolean", "Boolean");
            _amountOf = inv.GetMethod("AmountOf", inst, null, new[] { typeof(int), typeof(bool) }, null);
            _removeItem = MethodPick.Find(inv, inst, "RemoveItem", "Int32", "Int32", "Boolean", "Boolean");
            _possessed = inv.GetField("_possessedItems", inst);
            Type possession = GameBridge.FindGameType("TheForest.Items.Inventory.InventoryItem");
            _possessedId = possession != null ? possession.GetField("_itemId", inst) : null;
            _possessedAmount = possession != null ? possession.GetField("_amount", inst) : null;
            _addItem = MethodPick.Find(inv, inst, "AddItem", "Int32", "Int32", "Boolean", "Boolean", "ItemProperties");
            Type view = GameBridge.FindGameType("TheForest.Items.Inventory.InventoryItemView");
            if (view != null)
            {
                _equipView = inv.GetMethod("Equip", inst, null, new[] { view, typeof(bool) }, null);
                _viewItem = view.GetProperty("ItemCache", inst);
            }
            Type item = GameBridge.FindGameType("TheForest.Items.Item");
            if (item != null)
            {
                _equipedEffect = item.GetField("_equipedStatEffect", inst);
                _matchType = MethodPick.Find(item, inst, "MatchType", "Types");
            }
            _specialItems = inv.GetField("_specialItems", inst);
            Type items = GameBridge.FindGameType("TheForest.Items.ItemDatabase");
            if (items != null) _itemById = items.GetMethod("ItemById", stat, null, new[] { typeof(int) }, null);
            Type utils = GameBridge.FindGameType("TheForest.Items.Utils.ItemUtils");
            // Two overloads: one effect, and the array the load step passes.
            _applyEffects = MethodPick.Find(utils, stat, "ApplyEffectsToStats", "StatEffect[]", "Boolean", "Int32");
            Type player = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            if (player != null) _animControl = player.GetField("AnimControl", stat);
            if (_animControl != null)
            {
                _carry = _animControl.FieldType.GetField("carry", inst);
                _dropBody = _animControl.FieldType.GetMethod("DropBody", inst, null, Type.EmptyTypes, null);
            }
        }

        /// Right after an in-place restore's load: equips what the save has
        /// in the equipment slots, and what `wanted` (the capture's held
        /// items) has beside them, in the restore's own frame.
        ///
        /// WHY (IL): the game does it 1.5 s after the load (PlayerInventory
        /// .OnDeserialized): HideAllEquiped, then per saved slot the item's
        /// equipped effects taken off the loaded stats, the slot cleared and
        /// unlocked, Equip(id, true) (AddItem when refused). Until then the
        /// hands were empty, and anything pulled out meanwhile was put away.
        /// Here the same calls run at once, for the items not held already,
        /// and the saved ids are taken, which makes the game skip its block
        /// (brfalse on _equipmentSlotsIds). Equip(id, true) can refuse on
        /// the item's cap, which the game only sets in that later step; the
        /// view overload it calls has no such check. A refusal (a slot still
        /// locked, the water) is tried again for 2.5 s. `done` gets the log
        /// note; never called once `stale` says a newer restore began.
        public IEnumerator EquipCaptured(List<int> wanted, Func<int, string> nameOf, Func<bool> stale, Action<string> done)
        {
            return Equipping(EquipCapturedSteps(wanted, nameOf, stale, done));
        }

        // A restore's own equip under way (EquipCaptured / ReEquip): the replay's put-back waits
        // for it, or the start's item lands in the hands after it (T-1142). A count, with the
        // time the first began: a coroutine Unity drops unfinished never runs its finally, so
        // the wait is bounded (HandPlan.EquipWait).
        private static int _equipping;
        private static float _equippingSince;

        /// A restore is putting its captured items back in the hands now (bounded
        /// as the replay's wait is): an item count that moves is the restore's
        /// doing, not the runner's (the timer's item-change splits, T-1340).
        public static bool HandsSettling
        {
            get { return HandPlan.EquipWait(_equipping, Time.realtimeSinceStartup - _equippingSince); }
        }

        private static IEnumerator Equipping(IEnumerator steps)
        {
            if (_equipping++ == 0) _equippingSince = Time.realtimeSinceStartup;
            try
            {
                while (steps.MoveNext()) yield return steps.Current;
            }
            finally { if (_equipping > 0) _equipping--; }
        }

        private IEnumerator EquipCapturedSteps(List<int> wanted, Func<int, string> nameOf, Func<bool> stale, Action<string> done)
        {
            int logs = CarriedLogs.Take();
            object inv = Resolve() && _inventory != null ? _inventory.GetValue(null) : null;
            if (inv == null || _equipById == null) { done("held items: not bound"); yield break; }
            BindEquip(inv.GetType());
            // Short right after the load, or not at all: one he drops while his hands fill stays dropped.
            if (logs > 0 && !new PlayerKeep().WantLogs(logs)) logs = 0;

            if (!EquipReady)
            {
                // The game's own step still comes: wait for it, as before.
                IEnumerator later = ReEquipSteps(wanted ?? new List<int>(), nameOf, stale, done);
                while (later.MoveNext()) yield return later.Current;
                yield break;
            }

            int[] saved = _slotIds.GetValue(inv) as int[];
            NoteHeld();
            string body = "";
            if (saved != null)
            {
                _slotIds.SetValue(inv, null);
                body = DropCarriedBody();
                EnableSpecialItems(inv, saved);
            }
            // An equip begun before or during the load may still be on its
            // way (the book's close, a key press): its slot reads empty
            // until it lands. The hands are judged once both are settled.
            DropDelayedEquip();
            float loaded = Time.realtimeSinceStartup;
            float settle = loaded;
            while ((SlotLocked(0) || HandsBusy()) && Time.realtimeSinceStartup - settle < 1f)
            {
                yield return null;
                if (stale()) yield break;
            }
            NoteHeld();
            if (PutAwayForeign(inv, saved, wanted))
            {
                // The lighter's put-away is animated and empties the slot at
                // its end, whatever is in it by then.
                float away = Time.realtimeSinceStartup;
                while (HandsBusy() && Time.realtimeSinceStartup - away < 2f)
                {
                    yield return null;
                    if (stale()) yield break;
                }
                NoteHeld();
            }
            string wornNote = RenewWorn(inv, saved);
            List<HandPlan.Step> steps = HandPlan.Build(saved, wanted, HeldIds());
            // The load has lifted the capture's logs already, and nothing is put on over them: a start with
            // the suit on and two logs came back without the suit (T-2510). Down first, up again after.
            PlayerKeep carried = null;
            List<string> before = null;
            string logsNote = "";
            if (HandPlan.RefusedOverLogs(steps) && !LogStore.Active)
            {
                carried = new PlayerKeep();
                if (!carried.TakeLogs()) carried = null;
                else { before = PreviousHeld(); logsNote = carried.LogsDown(true); }
            }
            string[] how = new string[steps.Count];
            string error = null;
            float start = Time.realtimeSinceStartup;
            bool first = true;
            while (steps.Count > 0)
            {
                bool all = true;
                for (int i = 0; i < steps.Count; i++)
                {
                    if (how[i] != null) continue;
                    try
                    {
                        if (first && !steps[i].FromBag) ReadySlot(inv, steps[i]);
                        how[i] = EquipOne(inv, steps[i]);
                    }
                    catch (Exception ex) { error = (ex.InnerException ?? ex).Message; }
                    if (how[i] == null) all = false;
                }
                first = false;
                if (all || Time.realtimeSinceStartup - start >= 2.5f) break;
                yield return new WaitForSecondsRealtime(0.1f);
                if (stale()) yield break;
            }

            // Equip hands over to a coroutine; what waits for the hands (a
            // blueprint, a ride) starts once the items are in their slots.
            List<int> equipped = new List<int>();
            for (int i = 0; i < steps.Count; i++)
            {
                if (how[i] != null) { equipped.Add(steps[i].Id); continue; }
                how[i] = "Equip refused";
                if (steps[i].FromBag || _addItem == null) continue;
                try
                {
                    FullCapacityWatch.Equipping = true;
                    if ((bool)_addItem.Invoke(inv, new object[] { steps[i].Id, 1, true, true, null })) how[i] += ", put in the bag";
                }
                catch (Exception ex) { error = (ex.InnerException ?? ex).Message; }
                finally { FullCapacityWatch.Equipping = false; }
            }
            float from = Time.realtimeSinceStartup;
            while (((equipped.Count > 0 && !HoldsAll(HeldIds(), equipped)) || SlotLocked(0) || HandsBusy()) &&
                   Time.realtimeSinceStartup - from < 1f)
            {
                yield return null;
                if (stale()) yield break;
            }
            NoteHeld();
            // Out of the water the game's own load lifted none, or not all (T-2514).
            if (logs > 0)
            {
                PlayerKeep late = carried ?? new PlayerKeep();
                if (late.WantLogs(logs) && carried == null) { carried = late; before = PreviousHeld(); }
            }
            if (carried != null)
            {
                StringBuilder lifted = new StringBuilder();
                IEnumerator up = LiftAgain(inv, carried, before, nameOf, stale, lifted);
                while (up.MoveNext()) yield return up.Current;
                if (stale()) yield break;
                if (lifted.Length > 0) logsNote += (logsNote.Length > 0 ? ", " : "") + lifted;
            }

            StringBuilder sb = new StringBuilder("held at capture:");
            bool any = false;
            for (int i = 0; wanted != null && i < wanted.Count; i++)
            {
                bool stepped = false;
                for (int k = 0; k < steps.Count; k++) if (steps[k].Id == wanted[i]) stepped = true;
                if (stepped) continue;
                sb.Append(any ? ", " : " ").Append(nameOf(wanted[i])).Append(" (kept)");
                any = true;
            }
            for (int i = 0; i < steps.Count; i++)
            {
                sb.Append(any ? ", " : " ").Append(nameOf(steps[i].Id)).Append(" (").Append(how[i]).Append(')');
                any = true;
            }
            if (!any) sb.Append(" nothing");
            sb.Append(", ").Append((int)((Time.realtimeSinceStartup - loaded) * 1000f)).Append(" ms after the load");
            if (body.Length > 0) sb.Append(", ").Append(body);
            if (logsNote.Length > 0) sb.Append(", ").Append(logsNote);
            if (wornNote.Length > 0) sb.Append(", ").Append(wornNote);
            string counts = SetCounts(inv, saved, wanted, nameOf);
            if (counts.Length > 0) sb.Append(", ").Append(counts);
            if (error != null) sb.Append(" | failed: ").Append(error);
            done(sb.ToString());
        }

        private const float LiftWait = 2.5f;

        /// The logs the state has, back on the shoulder once the hands are filled. The game refuses a lift while
        /// it still counts him as swimming: asked again every 0.1 s, at most LiftWait. `before`: what dropping
        /// the logs brings out (PreviousHeld). Ends early once `stale`.
        private IEnumerator LiftAgain(object inv, PlayerKeep carried, List<string> before, Func<int, string> nameOf, Func<bool> stale, StringBuilder note)
        {
            // The first log puts what the hands hold away again; the lighter goes on over them.
            List<int> on = HeldIds();
            string up = carried.LogsUp();
            float from = _equippingSince = Time.realtimeSinceStartup;
            while (carried.LogsShort() && Time.realtimeSinceStartup - from < LiftWait)
            {
                yield return new WaitForSecondsRealtime(0.1f);
                if (stale()) yield break;
                up = carried.LogsUp();
            }
            note.Append(up);
            float waited = Time.realtimeSinceStartup - from;
            if (waited >= 0.05f) note.Append(" after ").Append(waited.ToString("0.0")).Append(" s");
            from = _equippingSince = Time.realtimeSinceStartup;
            while (HandsBusy() && Time.realtimeSinceStartup - from < 3f) { yield return null; if (stale()) yield break; }
            if (!HoldsAll(HeldIds(), on))
            {
                List<HandPlan.Step> again = HandPlan.Build(null, on, HeldIds());
                bool[] back = new bool[again.Count];
                string error = null;
                EquipOnce(inv, again, back, ref error);
                for (int i = 0; i < again.Count; i++) note.Append(note.Length > 0 ? ", " : "").Append(nameOf(again[i].Id)).Append(back[i] ? " (put away by the logs, equipped again)" : " (put away by the logs)");
                if (error != null) note.Append(" | failed: ").Append(error);
                from = Time.realtimeSinceStartup;
                while ((SlotLocked(0) || HandsBusy()) && Time.realtimeSinceStartup - from < 1f) { yield return null; if (stale()) yield break; }
            }
            SetPreviousHeld(before);   // what dropping them brings out
            NoteHeld();
        }

        // The save's bag (LoadStep.BagLoaded); null: not read this restore.
        private static Dictionary<int, int> _bagLoaded;
        // The save's equipment slots, before UnstowSavedSlots adds to them.
        private static int[] _slotsLoaded;
        // Every item seen in a hand since the save's bag came in.
        private static readonly List<int> _handled = new List<int>();

        private void NoteHeld()
        {
            List<int> held = HeldIds();
            for (int i = 0; i < held.Count; i++) if (!_handled.Contains(held[i])) _handled.Add(held[i]);
        }

        private static Dictionary<int, int> Bag(object inv)
        {
            Dictionary<int, int> d = new Dictionary<int, int>();
            IList list = _possessed != null && _possessedId != null && _possessedAmount != null ? _possessed.GetValue(inv) as IList : null;
            for (int i = 0; list != null && i < list.Count; i++)
            {
                if (list[i] == null) continue;
                int id = (int)_possessedId.GetValue(list[i]), had;
                d.TryGetValue(id, out had);
                d[id] = had + (int)_possessedAmount.GetValue(list[i]);
            }
            return d;
        }

        // The hands' items counted against the save, one each way. Too many:
        // a hand's item was drawn from the bag of before the load, and kept
        // through a load whose save has it in the bag (a capture with the
        // book open), or put away after the load - two plane axes (bridge,
        // 2026-12-21). Missing: pulled out of the loaded bag by a key press,
        // then dropped by the equip of the captured item. The save's bag is
        // read before a key can take from it (LoadStep.BagLoaded); read at
        // the load's end, the item's return looked like one too many and the
        // axe was gone (bridge, 2026-12-22).
        private string SetCounts(object inv, int[] saved, List<int> wanted, Func<int, string> nameOf)
        {
            if (_bagLoaded == null) return "the save's bag not read, the hands' items not counted";
            if (_removeItem == null || _addItem == null || _possessed == null) return "";
            // An equip still under way has its item neither in the bag nor in
            // a slot.
            bool settled = !SlotLocked(0) && !HandsBusy();
            string taken = "", given = "";
            try
            {
                List<int> ids = new List<int>(_handled);
                for (int i = 0; saved != null && i < saved.Length; i++) if (!ids.Contains(saved[i])) ids.Add(saved[i]);
                for (int i = 0; wanted != null && i < wanted.Count; i++) if (!ids.Contains(wanted[i])) ids.Add(wanted[i]);
                Dictionary<int, int> now = Bag(inv);
                List<int> held = HeldIds();
                for (int i = 0; i < ids.Count; i++)
                {
                    if (ids[i] <= 0) continue;
                    int was, has;
                    _bagLoaded.TryGetValue(ids[i], out was);
                    now.TryGetValue(ids[i], out has);
                    bool inSlot = _slotsLoaded != null && Array.IndexOf(_slotsLoaded, ids[i]) >= 0;
                    int off = HandPlan.Off(was, inSlot, has + (held.Contains(ids[i]) ? 1 : 0));
                    if (off > 0 && has > 0)
                    {
                        if ((bool)_removeItem.Invoke(inv, new object[] { ids[i], 1, false, false }))
                            taken += (taken.Length > 0 ? ", " : "one too many taken out of the bag: ") + nameOf(ids[i]);
                    }
                    else if (off < 0 && settled && _slotsLoaded != null)
                    {
                        FullCapacityWatch.Equipping = true;
                        try
                        {
                            if ((bool)_addItem.Invoke(inv, new object[] { ids[i], 1, true, true, null }))
                                given += (given.Length > 0 ? ", " : "one missing put in the bag: ") + nameOf(ids[i]);
                        }
                        finally { FullCapacityWatch.Equipping = false; }
                    }
                }
            }
            catch (Exception ex) { return "counting the hands' items failed (" + (ex.InnerException ?? ex).Message + ")"; }
            return taken + (taken.Length > 0 && given.Length > 0 ? ", " : "") + given;
        }

        // With the saved ids taken, the game's step no longer tells the
        // special items (lighter, compass) in the hands that they are
        // owned; it does before it equips (IL).
        private void EnableSpecialItems(object inv, int[] saved)
        {
            try
            {
                GameObject special = _specialItems != null ? _specialItems.GetValue(inv) as GameObject : null;
                if (special == null || _itemById == null || _matchType == null) return;
                object kind = Enum.ToObject(_matchType.GetParameters()[0].ParameterType, SpecialItemType);
                for (int i = 0; i < saved.Length; i++)
                {
                    if (saved[i] <= 0) continue;
                    object item = _itemById.Invoke(null, new object[] { saved[i] });
                    if (item != null && (bool)_matchType.Invoke(item, new[] { kind })) special.SendMessage("PickedUpSpecialItem", saved[i]);
                }
            }
            catch (Exception ex) { _log.LogWarning("Savestate: enabling the held special items failed: " + (ex.InnerException ?? ex).Message); }
        }

        // Something pulled out while the load ran (HideAllEquiped's part):
        // a hand holding what neither the save nor the capture has.
        // True when one was put away.
        private bool PutAwayForeign(object inv, int[] saved, List<int> wanted)
        {
            if (saved == null && wanted == null) return false;
            List<int> ours = new List<int>();
            if (saved != null) ours.AddRange(saved);
            if (wanted != null) ours.AddRange(wanted);
            bool right = _stashWeapon != null && HandPlan.PutAway(IdInSlot(0), ours);
            bool left = _stashLeftHand != null && HandPlan.PutAway(IdInSlot(1), ours);
            bool worn = TakeOffWorn(ours).Length > 0;   // put on while the load ran (diving in a cave does)
            try
            {
                // The loaded bag may be full already: no "can't carry more".
                FullCapacityWatch.Equipping = true;
                if (right) _stashWeapon.Invoke(inv, new object[] { false });
                if (left) _stashLeftHand.Invoke(inv, null);
            }
            catch (Exception ex) { _log.LogWarning("Savestate: stashing held items failed: " + (ex.InnerException ?? ex).Message); }
            finally { FullCapacityWatch.Equipping = false; }
            return right || left || worn;
        }

        // PlayerInventory.EquipPreviousWeaponDelayed only sets a time 0.45 s
        // ahead, at which the game equips the previous weapon; Equip itself
        // clears it with this value (IL). One set before the restore would
        // land in the restored hands.
        private void DropDelayedEquip()
        {
            try
            {
                object inv = Resolve() && _inventory != null ? _inventory.GetValue(null) : null;
                if (inv == null) return;
                FieldInfo at = inv.GetType().GetField("_equipPreviousTime", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (at != null && at.FieldType == typeof(float)) at.SetValue(inv, float.MaxValue);
            }
            catch (Exception) { }
        }

        // What stays worn through the load gets its equip effect again, as Equip gives it: the loaded stats
        // say UseRebreather false, and the kept rebreather was worn without air (bridge, 2026-12-22, T-1081).
        // Taken off first when the save has it in a slot, since those stats hold it already (as ReadySlot).
        private string RenewWorn(object inv, int[] saved)
        {
            string renewed = "";
            try
            {
                Array slots = _equipmentSlots.GetValue(inv) as Array;
                for (int i = HandPlan.FirstWorn; slots != null && i < slots.Length; i++)
                {
                    int id = IdInSlot(i);
                    object view = id > 0 ? ViewOf(inv, id, 0) : null;
                    object item = view != null ? _viewItem.GetValue(view, null) : null;
                    if (item == null) continue;
                    object effect = _equipedEffect.GetValue(item);
                    if (saved != null && Array.IndexOf(saved, id) >= 0) _applyEffects.Invoke(null, new object[] { effect, false, 1 });
                    _applyEffects.Invoke(null, new object[] { effect, true, 1 });
                    renewed += (renewed.Length > 0 ? ", " : "worn, its effect given again: ") + "item " + id;
                }
            }
            catch (Exception ex) { _log.LogWarning("Savestate: the effect of what is worn failed: " + (ex.InnerException ?? ex).Message); }
            return renewed;
        }

        // The game's step for a saved slot: the item's equipped effects off
        // the loaded stats (Equip puts them on again), the slot cleared and
        // unlocked.
        private void ReadySlot(object inv, HandPlan.Step step)
        {
            object view = ViewOf(inv, step.Id, 0);
            object item = view != null ? _viewItem.GetValue(view, null) : null;
            if (item != null) _applyEffects.Invoke(null, new object[] { _equipedEffect.GetValue(item), false, 1 });
            Array slots = _equipmentSlots.GetValue(inv) as Array;
            if (slots != null && step.Slot < slots.Length) slots.SetValue(null, step.Slot);
            _unlockSlot.Invoke(inv, new[] { Enum.ToObject(_unlockSlot.GetParameters()[0].ParameterType, step.Slot) });
        }

        // How it was equipped, or null when the game refused.
        private string EquipOne(object inv, HandPlan.Step step)
        {
            if ((bool)_equipById.Invoke(inv, new object[] { step.Id, !step.FromBag })) return step.FromBag ? "equipped from the bag" : "equipped";
            if (step.FromBag || _equipView == null || _amountOf == null) return null;
            object view = ViewOf(inv, step.Id, (int)_amountOf.Invoke(inv, new object[] { step.Id, false }));
            return view != null && (bool)_equipView.Invoke(inv, new object[] { view, true }) ? "equipped past its cap" : null;
        }

        // The inventory's view of an item, the `index`-th or the last.
        private object ViewOf(object inv, int id, int index)
        {
            IDictionary cache = _itemViewsCache != null ? _itemViewsCache.GetValue(inv) as IDictionary : null;
            IList views = cache != null && cache.Contains(id) ? cache[id] as IList : null;
            if (views == null || views.Count == 0) return null;
            UnityEngine.Object v = views[Mathf.Clamp(index, 0, views.Count - 1)] as UnityEngine.Object;
            return v != null ? v : null;
        }

        // HideAllEquiped's first line: a body on the shoulder is dropped.
        private static string DropCarriedBody()
        {
            try
            {
                object control = _animControl != null ? _animControl.GetValue(null) : null;
                if (control == null || _carry == null || _dropBody == null || !(bool)_carry.GetValue(control)) return "";
                _dropBody.Invoke(control, null);
                return "the carried body dropped";
            }
            catch (Exception ex) { return "dropping the carried body failed (" + (ex.InnerException ?? ex).Message + ")"; }
        }

        /// After a Full load: puts away and equips again what the hands held
        /// at capture. The load equips them while the player is still being
        /// set up, and the animator never got the item's flag (`axeHeld`,
        /// `lighterHeld` off): the axe hung at the side, the lighter clicked
        /// without light (author, v0.24.43). A stash and Equip through the
        /// bridge set the flags and the arm layers came back.
        /// Putting the lighter away is animated and locks the left hand
        /// until it ends; swinging through a restart it outlasted a fixed
        /// 0.5 s and Equip was refused - the lighter gone (runner
        /// sxczurass, bridge v0.24.45). So wait until the hands are free,
        /// and retry a refused Equip for a while. An in-place restore that
        /// starts meanwhile (`stale`) has its own hands: it stops then.
        /// `logs`: how many the state has in the arms, lifted once the hands are filled (CarriedLogs, T-2514);
        /// asked at each step, 0 once they are not this load's to lift any more. `wanted` empty: the logs alone,
        /// the hands are left as they are.
        public IEnumerator RefreshHeld(List<int> wanted, Func<int> logs, Func<int, string> nameOf, Func<bool> stale, Action<string> done)
        {
            yield return new WaitForSecondsRealtime(0.3f);
            float start = Time.realtimeSinceStartup;
            while (HandsBusy() && Time.realtimeSinceStartup - start < 2f) yield return null;
            if (stale()) yield break;

            object inv = _inventory != null ? _inventory.GetValue(null) : null;
            if (inv == null || _equipById == null || _stashWeapon == null || _stashLeftHand == null)
            {
                done("held at capture: not refreshed (not bound)");
                yield break;
            }
            List<string> before = logs() > 0 ? PreviousHeld() : null;
            string error = null;
            try
            {
                if (wanted.Count > 0)
                {
                    _stashWeapon.Invoke(inv, new object[] { false });
                    _stashLeftHand.Invoke(inv, null);
                }
            }
            catch (Exception ex) { error = (ex.InnerException ?? ex).Message; }
            if (error != null) { done("held at capture: putting away failed (" + error + ")"); yield break; }

            yield return new WaitForSecondsRealtime(0.5f);
            float freeStart = Time.realtimeSinceStartup;
            while (HandsBusy() && Time.realtimeSinceStartup - freeStart < 3f) yield return null;
            float busyFor = Time.realtimeSinceStartup - freeStart;
            if (stale()) yield break;

            // Equip each; a refused one is tried again every 0.1 s for 2 s. What is worn was not put
            // away above: once it is on there is nothing to do (asked each time, the load may still be at it).
            bool[] done_ = new bool[wanted.Count];
            bool[] worn = new bool[wanted.Count];
            int[] tries = new int[wanted.Count];
            string failure = null;
            float equipStart = Time.realtimeSinceStartup;
            while (true)
            {
                bool all = true;
                try
                {
                    List<int> slots = SlotIds(inv);
                    for (int i = 0; i < wanted.Count; i++)
                    {
                        if (done_[i]) continue;
                        if (HandPlan.IsWorn(slots, wanted[i])) { done_[i] = worn[i] = true; continue; }
                        tries[i]++;
                        done_[i] = (bool)_equipById.Invoke(inv, new object[] { wanted[i], false });
                        if (!done_[i]) all = false;
                        else LightAtFirstStrike(wanted[i]);
                    }
                }
                catch (Exception ex) { failure = (ex.InnerException ?? ex).Message; break; }
                if (all || Time.realtimeSinceStartup - equipStart >= 2f) break;
                yield return new WaitForSecondsRealtime(0.1f);
                if (stale()) yield break;
            }

            StringBuilder sb = new StringBuilder("held at capture, equipped again for the animator:");
            for (int i = 0; i < wanted.Count; i++)
            {
                sb.Append(i == 0 ? " " : ", ").Append(nameOf(wanted[i]));
                if (worn[i]) sb.Append(" (worn)");
                else if (!done_[i]) sb.Append(" (Equip refused ").Append(tries[i]).Append("x)");
                else if (tries[i] > 1) sb.Append(" (on try ").Append(tries[i]).Append(')');
            }
            if (wanted.Count == 0) sb.Append(" nothing");
            if (logs() > 0)
            {
                // Not before the load's own inventory step is through: it drops what is carried.
                while (LoadStep.StepRunning) { yield return null; if (stale()) yield break; }
                List<int> equipped = new List<int>();
                for (int i = 0; i < wanted.Count; i++) if (done_[i]) equipped.Add(wanted[i]);
                float slotFrom = Time.realtimeSinceStartup;
                while (((equipped.Count > 0 && !HoldsAll(HeldIds(), equipped)) || SlotLocked(0) || HandsBusy()) && Time.realtimeSinceStartup - slotFrom < 1f)
                {
                    yield return null;
                    if (stale()) yield break;
                }
                PlayerKeep carried = new PlayerKeep();
                int lift = logs();
                if (lift > 0 && carried.WantLogs(lift))
                {
                    StringBuilder lifted = new StringBuilder();
                    IEnumerator up = Equipping(LiftAgain(inv, carried, before, nameOf, delegate { return stale() || logs() == 0; }, lifted));
                    while (up.MoveNext()) yield return up.Current;
                    if (stale()) yield break;
                    if (lifted.Length > 0) sb.Append(", ").Append(lifted);
                }
            }
            if (busyFor >= 0.05f) sb.Append(" - hands busy ").Append(busyFor.ToString("0.0")).Append(" s first");
            if (failure != null) sb.Append(" | failed: ").Append(failure);
            // An accepted Equip is not yet an item in the hand: taking it out is animated in
            // game time. Whoever waits for this job to stop time (the first-move wait,
            // T-1179: PC 2026-12-22, lighter and axe not in the hands through the wait after
            // a surface Full load, back 3 s into the run) gets it only once that has run:
            // half a second in which time ran, then until the hands are free and the left arm
            // has finished raising what it holds (3 s at most). The arm: the lighter was held
            // and lit but below the picture for the whole wait, the animator's `leftArm` layer
            // stopped at 0.61 of its raising state (PC 2026-12-22, T-1271 d).
            float landFrom = Core.RanClock.Now;
            Animator arms = null;
            int leftArm = -1;
            try
            {
                arms = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Animator") as Animator;
                if (arms != null) leftArm = arms.GetLayerIndex("leftArm");
            }
            catch (Exception) { arms = null; }
            float raised = 0f;
            while (Core.RanClock.Now - landFrom < 0.5f ||
                   ((HandsBusy() || ArmRaising(arms, leftArm)) && Core.RanClock.Now - landFrom < 3f))
            {
                if (Core.RanClock.Now - landFrom >= 0.5f) raised = Core.RanClock.Now - landFrom - 0.5f;
                yield return null;
                if (stale()) yield break;
            }
            if (Core.RanClock.Now - landFrom >= 3f) sb.Append(" - the hands were still coming up after 3 s, not waited for");
            else if (raised >= 0.05f) sb.Append(" - the hands came up ").Append(raised.ToString("0.0")).Append(" s later");
            done(sb.ToString());
        }

        // Taken out, the lighter strikes every 0.5 s and each strike lights it 1 time in 2, the 10th always
        // (`_maxSparksBeforeLight`, IL). The world of a first-move wait stops about 1 s after the Equip,
        // after one strike or two: unlit in some restarts, lit in others (T-2541). A strike that fails
        // its chance adds 1 to the count and lights if that makes it equal to the most: one below, the
        // first strike always lights, and the game sets the count back. At the most it went to 11
        // and could never be equal again (live, 5 of 8 unlit).
        // Asked as an Equip is accepted, before any strike: later it could be lit already, and the
        // count left there would force the next one too.
        private void LightAtFirstStrike(int equipped)
        {
            try
            {
                Component lighter = HeldFx.Lighter();
                if (lighter == null) return;
                Type t = lighter.GetType();
                FieldInfo id = t.GetField("_itemId", HeldFx.Any), sparks = t.GetField("_sparks", HeldFx.Any), max = t.GetField("_maxSparksBeforeLight", HeldFx.Any);
                if (id == null || sparks == null || max == null) return;
                if ((int)id.GetValue(lighter) == equipped) sparks.SetValue(lighter, (int)max.GetValue(lighter) - 1);
            }
            catch (Exception ex) { _log.LogWarning("Savestate: the lighter's strikes not set: " + (ex.InnerException ?? ex).Message); }
        }

        // The player animator's `leftArm` layer while it raises the left hand's item: the state
        // read live (hash 425455377; it ends into 574543410, where the hand is in view), or any
        // transition on that layer. By the hash of their names (matched offline, not read
        // live) the two are leftArm.idleToLighterIdle and leftArm.lighterIgnite. False when the animator or the layer is not there.
        private const int LeftArmRaisingState = 425455377;

        private static bool ArmRaising(Animator arms, int layer)
        {
            try
            {
                if (arms == null || layer < 0 || !arms.isActiveAndEnabled) return false;
                if (arms.IsInTransition(layer)) return true;
                AnimatorStateInfo st = arms.GetCurrentAnimatorStateInfo(layer);
                return st.fullPathHash == LeftArmRaisingState || st.shortNameHash == LeftArmRaisingState;
            }
            catch (Exception) { return false; }
        }

        // After an in-place restore, enemies as after a load (game-notes
        // *Enemies across an in-place restore*). v0.24.5-0.24.9 ran
        // restartEnemiesFromPauseMenu, which REMOVES every enemy when
        // currentMaxActiveMutants is 0 - and that is 0 whenever
        // Cheats.NoEnemies holds, which in Creative is "Allow enemies" off
        // (PlayerPreferences.AllowEnemiesCreative; the author's game had it
        // off while fighting cave enemies, and every restore removed them).
        // Now: enemies off -> leave them; the restore's own NotInACave
        // already restarted the families (PlayerStats.NotInACave calls
        // startSetupFamilies unless delayedMutantSpawnCheck) -> nothing
        // more, a second setupFamilies would run beside the first;
        // otherwise the game's startSetupFamilies.
        public string RespawnEnemies(bool surfaceMessageSent)
        {
            if (!Resolve() || _mutantControler == null || _startSetupFamilies == null) return "enemies: not bound";
            try
            {
                MonoBehaviour ctrl = _mutantControler.GetValue(null) as MonoBehaviour;
                if (ctrl == null) return "enemies: no spawn controller in this scene";

                if (_hordeActive != null && (bool)_hordeActive.GetValue(ctrl)) return "enemies: horde mode - left to the game";

                bool off = false;
                try { off = _noEnemies != null && (bool)_noEnemies.GetValue(null, null); }
                catch (Exception) { }
                if (off) return "enemies: off in this game (Peaceful, or Creative with 'Allow enemies' off) - left as they are";

                if (surfaceMessageSent && !DelayedMutantSpawnCheck())
                    return "enemies: families restarted by the game (leaving the cave state)";

                _startSetupFamilies.Invoke(ctrl, null);
                return "enemies: families restarted (the game's setup)";
            }
            catch (Exception ex)
            {
                return "enemies: respawn failed (" + (ex.InnerException ?? ex).Message + ")";
            }
        }

        /// The player's own cave game after a replay (T-2518): the game keeps the surface families for the
        /// first 30 s in a cave (InACave: delayedMutantSpawnCheck, doRemoveWorldMutants), and an exit in that
        /// time starts none. `kept` true = those 30 s begin now; false = over, so an exit starts new ones.
        public void SurfaceKeptInCave(bool kept)
        {
            try
            {
                MonoBehaviour stats = _playerStats != null ? _playerStats.GetValue(null) as MonoBehaviour : null;
                if (stats == null || _delayedSpawnCheck == null) return;
                stats.CancelInvoke("doRemoveWorldMutants");
                _delayedSpawnCheck.SetValue(stats, kept);
                if (kept) stats.Invoke("doRemoveWorldMutants", 30f);
            }
            catch (Exception ex) { _log.LogWarning("Savestate: the surface families' 30 s in a cave not set: " + (ex.InnerException ?? ex).Message); }
        }

        /// The 30 s run.
        public bool SurfaceStillKept { get { return DelayedMutantSpawnCheck(); } }

        private bool DelayedMutantSpawnCheck()
        {
            try
            {
                object stats = _playerStats != null ? _playerStats.GetValue(null) : null;
                return stats != null && _delayedSpawnCheck != null && (bool)_delayedSpawnCheck.GetValue(stats);
            }
            catch (Exception) { return false; }
        }

        // Dead cannibals are clones of clsragdollify.vargamragdoll made at
        // death (clsragdollify.metgoragdoll: Instantiate at the scene root),
        // with no save identifier, so neither LoadNow nor the delete step
        // touches them (author, v0.24.7: bodies and severed limbs stayed
        // after an in-place restore). Author, 2026-09-24: an in-place
        // restore clears them. Clones that DO carry an identifier are the
        // serializer's and are left alone.
        public string ClearCorpses()
        {
            if (!Resolve()) return "bodies: not bound";
            try
            {
                if ((_ragdollNames == null || _ragdollNames.Count == 0) && _ragdollifyType != null && _ragdollPrefab != null)
                {
                    HashSet<string> names = new HashSet<string>();
                    UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(_ragdollifyType);
                    for (int i = 0; i < all.Length; i++)
                    {
                        Transform prefab = all[i] != null ? _ragdollPrefab.GetValue(all[i]) as Transform : null;
                        if (prefab != null) names.Add(prefab.name + "(Clone)");
                    }
                    if (names.Count > 0) _ragdollNames = names;
                }

                int removed = 0, kept = 0;
                for (int s = 0; s < SceneManager.sceneCount; s++)
                {
                    UnityEngine.SceneManagement.Scene scene = SceneManager.GetSceneAt(s);
                    if (!scene.isLoaded) continue;
                    GameObject[] roots = scene.GetRootGameObjects();
                    for (int i = 0; i < roots.Length; i++)
                    {
                        GameObject go = roots[i];
                        if (go == null || !IsBody(go.name)) continue;
                        // The root's own id only: a body's weapon prop carries
                        // one deep inside (FireStick/StickFlame/Sparks, seen
                        // live 2026-09-24), which kept every body.
                        if (_uniqueIdType != null && go.GetComponent(_uniqueIdType) != null) { kept++; continue; }
                        UnityEngine.Object.Destroy(go);
                        removed++;
                    }
                }
                return "bodies: " + removed + " removed" + (kept > 0 ? ", " + kept + " with a save id kept" : "");
            }
            catch (Exception ex)
            {
                return "bodies: clearing failed (" + (ex.InnerException ?? ex).Message + ")";
            }
        }

        // A body is a scene-root clone of mutantTypeSetup.dummyMutant -
        // "mutant_male_Dummy(Clone)" and its kin (seen live through the test
        // bridge, 2026-09-24: dummyTypeSetup, destroyAfter, setupFeeding, no
        // save identifier). The ragdoll clones are the older rule.
        private bool IsBody(string name)
        {
            if (name.EndsWith("_Dummy(Clone)", StringComparison.Ordinal)) return true;
            return _ragdollNames != null && _ragdollNames.Contains(name);
        }

        /// The plane wreck: PlaneCrashController.OnDeserialized schedules
        /// setupCrashedPlane (0.3 s), and loadCrashPlane instantiates a new
        /// Hull(Clone) into spawnedHullPrefab without destroying the old one
        /// - a load starts from none, an in-place restore added one more each
        /// time, with every wreck pickup (the growing "Axe Plane xN").
        /// Call a second or so after the restore: removes the other wrecks.
        /// With each its nav cutters: a gridObjectBlocker on a mesh
        /// collider (the hull's `collision_hull`) instantiates a
        /// `navCubeCutter(Clone)` at the scene root, not under the wreck
        /// (gridObjectBlocker.doNavCut, IL), so it outlived its wreck - one
        /// more navmesh obstacle at the same spot for every Quick load
        /// (bridge, T-0202: 12 after 12 restores, only the live wreck's own
        /// referenced). A load never destroys a wreck; the live one keeps
        /// its own, so the obstacle stays as a load leaves it. Behind the
        /// `[Performance]` switch RestoreRemoveWreckCutters (PerfPatches 18).
        public string ClearOldPlaneHulls()
        {
            if (_planeCrash == null || _spawnedHull == null) return "plane: not bound";
            try
            {
                object ctrl = _planeCrash.GetValue(null);
                GameObject current = ctrl != null ? _spawnedHull.GetValue(ctrl) as GameObject : null;
                if (current == null) return "plane: no wreck";

                int removed = 0, cutters = 0;
                for (int s = 0; s < SceneManager.sceneCount; s++)
                {
                    UnityEngine.SceneManagement.Scene scene = SceneManager.GetSceneAt(s);
                    if (!scene.isLoaded) continue;
                    GameObject[] roots = scene.GetRootGameObjects();
                    for (int i = 0; i < roots.Length; i++)
                    {
                        GameObject go = roots[i];
                        if (go == null || go == current || go.name != current.name) continue;
                        if (PerfPatches.RestoreRemoveWreckCutters) cutters += DestroyOwnCutters(go);
                        WreckNav.Removing(go);
                        UnityEngine.Object.Destroy(go);
                        removed++;
                    }
                }
                return "plane: " + (removed > 0 ? removed + " old wreck(s) removed" + (cutters > 0 ? " with " + cutters + " nav cutter(s)" : "")
                                                : "one wreck");
            }
            catch (Exception ex) { return "plane: failed (" + (ex.InnerException ?? ex).Message + ")"; }
        }

        private static bool _planeBound;
        private static MethodInfo _setupPlane, _loadPlane;   // PlaneCrashController.setupCrashedPlane(), .loadCrashPlane()

        /// Makes the new wreck now. PlaneCrashController.OnDeserialized
        /// invokes setupCrashedPlane 0.3 s on, which invokes loadCrashPlane
        /// 0.15 s after that (IL): the wreck's instantiate and set-up were a
        /// hitch of their own half a second into the restart (T-1046). Both
        /// waits are cancelled and the calls made here, in the game's order.
        public string MakePlaneNow()
        {
            try
            {
                MonoBehaviour ctrl = _planeCrash != null ? _planeCrash.GetValue(null) as MonoBehaviour : null;
                if (ctrl == null) return "";
                if (!_planeBound)
                {
                    _planeBound = true;
                    const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    _setupPlane = ctrl.GetType().GetMethod("setupCrashedPlane", inst, null, Type.EmptyTypes, null);
                    _loadPlane = ctrl.GetType().GetMethod("loadCrashPlane", inst, null, Type.EmptyTypes, null);
                }
                if (_setupPlane == null || _loadPlane == null || !ctrl.IsInvoking("setupCrashedPlane")) return "";
                ctrl.CancelInvoke("setupCrashedPlane");
                _setupPlane.Invoke(ctrl, null);
                if (!ctrl.IsInvoking("loadCrashPlane")) return "plane: the game has no place for the wreck";
                ctrl.CancelInvoke("loadCrashPlane");
                _loadPlane.Invoke(ctrl, null);
                return "plane: new wreck made with the restore";
            }
            catch (Exception ex) { return "plane: failed (" + (ex.InnerException ?? ex).Message + ")"; }
        }

        // gridObjectBlocker.cutGo: the navCubeCutter it made (private).
        private static Type _blockerType;
        private static FieldInfo _blockerCut;
        private static bool _blockerBound;

        /// Destroys the root-level nav cutters `hull`'s blockers made (the
        /// ones under the hull go with it). Returns how many.
        private static int DestroyOwnCutters(GameObject hull)
        {
            if (!_blockerBound)
            {
                _blockerBound = true;
                _blockerType = GameBridge.FindGameType("gridObjectBlocker");
                if (_blockerType != null)
                    _blockerCut = _blockerType.GetField("cutGo", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            }
            if (_blockerType == null || _blockerCut == null || _blockerCut.FieldType != typeof(GameObject)) return 0;
            int n = 0;
            Component[] blockers = hull.GetComponentsInChildren(_blockerType, true);
            for (int i = 0; i < blockers.Length; i++)
            {
                GameObject cut = _blockerCut.GetValue(blockers[i]) as GameObject;
                if (cut == null || cut.transform.IsChildOf(hull.transform)) continue;
                UnityEngine.Object.Destroy(cut);
                n++;
            }
            return n;
        }

        /// The wreck the game keeps (PlaneCrashController.spawnedHullPrefab),
        /// or null.
        public GameObject CurrentPlaneHull()
        {
            if (_planeCrash == null || _spawnedHull == null) return null;
            try
            {
                object ctrl = _planeCrash.GetValue(null);
                return ctrl != null ? _spawnedHull.GetValue(ctrl) as GameObject : null;
            }
            catch (Exception) { return null; }
        }

        /// Blood on the player is PlayerStats.IsBloody plus the skin and
        /// weapon it painted; the save does not hold it. The game's own wash
        /// (GotCleanReal, what water does) clears it - and mud and burning
        /// too. Confirmed in game through the bridge (author, 2026-09-24).
        public string Wash()
        {
            if (_gotCleanReal == null || _isBloody == null || _playerStats == null) return "blood: not bound";
            try
            {
                object stats = _playerStats.GetValue(null);
                if (stats == null) return "blood: no player";
                bool before = (bool)_isBloody.GetValue(stats, null);
                _gotCleanReal.Invoke(stats, null);
                // The wash puts a burning player out; its pending end of the
                // burn would cut a new one short (T-0419).
                MonoBehaviour statsBehaviour = stats as MonoBehaviour;
                if (statsBehaviour != null) statsBehaviour.CancelInvoke("StopBurning");
                bool after = (bool)_isBloody.GetValue(stats, null);
                if (!before) return "";
                return after ? "blood: still bloody (the game refused the wash)" : "blood: washed";
            }
            catch (Exception ex) { return "blood: wash failed (" + (ex.InnerException ?? ex).Message + ")"; }
        }

        /// Live cannibals and live family spawners, or -1 when unknown.
        public void CountEnemies(out int cannibals, out int families)
        {
            cannibals = families = -1;
            try
            {
                object ctrl = _mutantControler != null ? _mutantControler.GetValue(null) : null;
                if (ctrl == null || _activeCannibals == null || _allWorldSpawns == null) return;
                cannibals = CountLive(_activeCannibals.GetValue(ctrl) as IList);
                families = CountLive(_allWorldSpawns.GetValue(ctrl) as IList);
            }
            catch (Exception) { }
        }

        private static int CountLive(IList list)
        {
            if (list == null) return -1;
            int n = 0;
            for (int i = 0; i < list.Count; i++)
            {
                UnityEngine.Object o = list[i] as UnityEngine.Object;
                if (o != null) n++;
            }
            return n;
        }

        /// The families' setup that an in-place restore starts dies partway
        /// (seen live, 2026-09-24): it despawns every cannibal and destroys
        /// the spawners, then spawned none (first test) or one family of six
        /// (second) and stopped, while the same call a few seconds later
        /// rebuilt them all. Call once the restore has settled, with the
        /// live family count from just before it: fewer now -> run it again.
        public string EnsureEnemies(int familiesBefore)
        {
            if (_startSetupFamilies == null) return "enemies: not bound";
            try
            {
                MonoBehaviour ctrl = _mutantControler != null ? _mutantControler.GetValue(null) as MonoBehaviour : null;
                if (ctrl == null) return "enemies: no spawn controller";
                if (_hordeActive != null && (bool)_hordeActive.GetValue(ctrl)) return "enemies: horde mode";
                bool off = false;
                try { off = _noEnemies != null && (bool)_noEnemies.GetValue(null, null); }
                catch (Exception) { }
                if (off) return "enemies: off in this game";

                int cannibals, families;
                CountEnemies(out cannibals, out families);
                string now = cannibals + " active, " + families + " famil" + (families == 1 ? "y" : "ies");
                bool short_ = (cannibals == 0 && families == 0) || (familiesBefore > 0 && families >= 0 && families < familiesBefore);
                if (!short_) return "enemies: " + now + " (" + familiesBefore + " before)";
                _startSetupFamilies.Invoke(ctrl, null);
                return "enemies: " + now + " of " + familiesBefore + " families before - the game's setup run again";
            }
            catch (Exception ex) { return "enemies: check failed (" + (ex.InnerException ?? ex).Message + ")"; }
        }

        /// Diagnostic: scene-root objects whose name suggests a dead enemy
        /// (body / ragdoll / dead / mutant / cannibal), counted by name.
        /// v0.24.10's ragdoll-clone rule removed nothing in the author's
        /// Normal game while bodies stayed, so the bodies are something
        /// else - this names them for the next fix.
        public string DescribeBodyCandidates()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>();
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                UnityEngine.SceneManagement.Scene scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i] == null || !roots[i].activeInHierarchy) continue;
                    string n = roots[i].name;
                    string l = n.ToLowerInvariant();
                    if (l.IndexOf("body") < 0 && l.IndexOf("ragdoll") < 0 && l.IndexOf("dead") < 0 &&
                        l.IndexOf("mutant") < 0 && l.IndexOf("cannibal") < 0 && l.IndexOf("corpse") < 0) continue;
                    int c;
                    counts.TryGetValue(n, out c);
                    counts[n] = c + 1;
                }
            }
            if (counts.Count == 0) return null;
            StringBuilder sb = new StringBuilder();
            foreach (KeyValuePair<string, int> kv in counts)
            {
                if (sb.Length > 900) { sb.Append(", ..."); break; }
                sb.Append(sb.Length == 0 ? "" : ", ").Append(kv.Key).Append(" x").Append(kv.Value);
            }
            return sb.ToString();
        }


        // ------------------------------------------------------------------
        // Save-routine steps. Each is individually guarded: a missing piece
        // is logged, not thrown.

        /// ForcedUnload(unload) on the greeble zones and every cave scene
        /// loader, as the game's save does. CheckInCave follows only on the
        /// way in, matching the game. skipSweep (a restore, PerfPatches 19):
        /// each Unload queues Invoke("DelayedCleanUp", 0.1) - a full
        /// UnloadUnusedAssets - cancelled here when this call queued it.
        private bool ForceUnloadStreaming(bool unload, bool checkInCave, bool skipSweep = false)
        {
            if (unload) _sweepsSkipped = 0;
            if (_greebleForcedUnload == null || _caveForcedUnload == null) return false;
            // What goes now is put up again before its fade is over (T-2274). A scene can go a few frames after it was told to.
            if (unload) PoolFade.CutFor(30f);
            else PoolFade.CutUntil(1f);
            try
            {
                object greeble = _greebleManager != null ? _greebleManager.GetValue(null) : null;
                Array loaders = _sceneLoaders != null ? _sceneLoaders.GetValue(null) as Array : null;

                // T-0504: a load still in flight at the forced unload queues its
                // sweep later, when it lands - hold a window in which a sweep of
                // anything not already sweeping is refused (PerfPatches 19).
                // The release (unload false) cancels what the window let queue.
                ForestOverlay.Data.SweepWindow window = PerfPatches.SweepWindow;
                bool release = !unload && window.IsOpen;
                if (unload && skipSweep)
                {
                    List<int> pre = new List<int>();
                    AddIfSweeping(greeble, pre);
                    if (loaders != null)
                        for (int i = 0; i < loaders.Length; i++) AddIfSweeping(loaders.GetValue(i), pre);
                    window.Open(pre, Time.realtimeSinceStartup);
                }

                if (greeble != null)
                {
                    bool queued = skipSweep && SweepQueued(greeble);
                    _greebleForcedUnload.Invoke(greeble, new object[] { unload });
                    if (checkInCave && _greebleCheckInCave != null) _greebleCheckInCave.Invoke(greeble, null);
                    if ((skipSweep && !queued) || (release && !WasPreQueued(greeble, window))) CancelSweep(greeble);
                }

                if (loaders != null)
                {
                    for (int i = 0; i < loaders.Length; i++)
                    {
                        object l = loaders.GetValue(i);
                        UnityEngine.Object uo = l as UnityEngine.Object;
                        if (l == null || (uo != null && uo == null)) continue;
                        bool queued = skipSweep && SweepQueued(l);
                        _caveForcedUnload.Invoke(l, new object[] { unload });
                        if (checkInCave && _caveCheckInCave != null) _caveCheckInCave.Invoke(l, null);
                        if ((skipSweep && !queued) || (release && !WasPreQueued(l, window))) CancelSweep(l);
                    }
                }
                if (release)
                {
                    _sweepsSkipped += window.Blocked;
                    window.Close();
                }
                return true;
            }
            catch (Exception ex)
            {
                if (unload || PerfPatches.SweepWindow.IsOpen) PerfPatches.SweepWindow.Close();
                _log.LogWarning("Savestate: ForcedUnload(" + unload + ") failed: " + (ex.InnerException ?? ex).Message);
                return false;
            }
        }

        /// The asset sweeps the last ForceUnloadStreaming cancelled.
        private int _sweepsSkipped;
        private const string SweepInvoke = "DelayedCleanUp";   // GreebleZonesManager / SceneUnloadInCave (IL)

        private static void AddIfSweeping(object o, List<int> ids)
        {
            MonoBehaviour mb = o as MonoBehaviour;
            if (mb != null && mb.IsInvoking(SweepInvoke)) ids.Add(mb.GetInstanceID());
        }

        private static bool WasPreQueued(object o, ForestOverlay.Data.SweepWindow window)
        {
            MonoBehaviour mb = o as MonoBehaviour;
            return mb != null && window.WasPreQueued(mb.GetInstanceID());
        }

        private static bool SweepQueued(object o)
        {
            MonoBehaviour mb = o as MonoBehaviour;
            return mb != null && mb.IsInvoking(SweepInvoke);
        }

        private void CancelSweep(object o)
        {
            MonoBehaviour mb = o as MonoBehaviour;
            if (mb == null || !mb.IsInvoking(SweepInvoke)) return;
            mb.CancelInvoke(SweepInvoke);
            _sweepsSkipped++;
        }

        /// ReParent (before saving) / UnParent (after) on held items that
        /// are inactive and carry a FakeParent - the game's exact filter.
        private void ReParentHeld(bool reParent)
        {
            MethodInfo m = reParent ? _reParent : _unParent;
            if (m == null || _itemSlots == null || _available == null || _fakeParentType == null) return;
            try
            {
                Array slots = _itemSlots.GetValue(null) as Array;
                if (slots == null) return;
                for (int s = 0; s < slots.Length; s++)
                {
                    object slot = slots.GetValue(s);
                    if (slot == null) continue;
                    GameObject[] items = _available.GetValue(slot) as GameObject[];
                    if (items == null) continue;
                    for (int i = 0; i < items.Length; i++)
                    {
                        GameObject go = items[i];
                        if (go == null || go.activeSelf) continue;
                        Component fp = go.GetComponent(_fakeParentType);
                        if (fp != null) m.Invoke(fp, null);
                    }
                }
            }
            catch (Exception ex)
            {
                _log.LogWarning("Savestate: " + (reParent ? "ReParent" : "UnParent") + " failed: " + (ex.InnerException ?? ex).Message);
            }
        }

        public bool CurrentIsCreative
        {
            get
            {
                try { return _isCreative != null && (bool)_isCreative.GetValue(null, null); }
                catch (Exception) { return false; }
            }
        }

        /// GameSetup.Difficulty ("Peaceful", "Normal", "Hard", "HardSurvival";
        /// Peaceful under Creative), or "" when unknown.
        public string CurrentBaseDifficulty { get { return BaseDifficultyName(); } }

        private string BaseDifficultyName()
        {
            try { if (_difficulty != null) return _difficulty.GetValue(null, null).ToString(); }
            catch (Exception) { }
            return "";
        }

        private string DifficultyName()
        {
            try
            {
                if (_isCreative != null && (bool)_isCreative.GetValue(null, null)) return "Creative";
                if (_difficulty != null) return _difficulty.GetValue(null, null).ToString();
            }
            catch (Exception) { }
            return "";
        }

        // ------------------------------------------------------------------
        private static void Call(MethodInfo m)
        {
            if (m == null) return;
            try { m.Invoke(null, null); }
            catch (Exception) { }
        }

        private static bool ReadBool(PropertyInfo p)
        {
            if (p == null) return false;
            try { return (bool)p.GetValue(null, null); }
            catch (Exception) { return false; }
        }

        private static string ReadString(PropertyInfo p, object o)
        {
            if (p == null) return null;
            try { return p.GetValue(o, null) as string; }
            catch (Exception) { return null; }
        }

        private static string Path(Transform t)
        {
            string s = t.name;
            int depth = 0;
            while (t.parent != null && depth++ < 4) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }

        // ------------------------------------------------------------------
        // The serialize's parts, from LevelSerializer.Progress: raised with
        // ("Storing", n / count) after each component's data is written, so
        // the first call ends the object listing (plus one component), the
        // last ends the components, and the call's return ends the packing
        // of the whole level (UnitySerializer.Serialize of the LevelData) -
        // plus, for SerializeLevel(bool), the wrapper's clean-up and base64.
        private sealed class SerializeTiming
        {
            public Stopwatch Clock;
            public long First = -1, Last, MaxGap;
            public int Calls;

            public void OnProgress(string section, float share)
            {
                if (Clock == null || section != "Storing") return;
                long now = Clock.ElapsedTicks;
                if (Calls == 0) First = now;
                else if (now - Last > MaxGap) MaxGap = now - Last;
                Last = now;
                Calls++;
            }
        }

        private void TimingOn(Stopwatch clock)
        {
            _timing.Clock = clock;
            _timing.First = -1;
            _timing.Last = _timing.MaxGap = 0;
            _timing.Calls = 0;
            if (_progress == null) return;
            try
            {
                if (_onProgress == null) _onProgress = _timing.OnProgress;
                _progress.AddEventHandler(null, _onProgress);
            }
            catch (Exception) { _progress = null; }
        }

        /// "" if the event was not seen, else the parts in ms.
        private string TimingOff(Stopwatch clock)
        {
            long end = clock.ElapsedTicks;
            if (_progress != null)
            {
                try { _progress.RemoveEventHandler(null, _onProgress); }
                catch (Exception) { _progress = null; }
            }
            SerializeTiming t = _timing;
            t.Clock = null;
            if (t.Calls == 0) return "";
            return "objects listed + 1st component " + Ms(t.First) + " ms, " + t.Calls + " components " + Ms(t.Last - t.First) +
                   " ms (largest " + Ms(t.MaxGap) + " ms), packed " + Ms(end - t.Last) + " ms";
        }

        private static string Ms(long ticks)
        {
            return (ticks * 1000.0 / Stopwatch.Frequency).ToString("0.0");
        }

        public static string Kb(int chars)
        {
            return chars >= 1024 * 1024
                ? (chars / (1024f * 1024f)).ToString("0.0") + " MB"
                : (chars / 1024) + " KB";
        }
    }
}
