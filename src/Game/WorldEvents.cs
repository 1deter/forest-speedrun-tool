using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The rest of the author's LiveSplit autosplitter, as named events.
    //
    // WHY
    // GameEvents covers the endgame cutscenes. The autosplitter
    // (1deter/auto-splitters, The Forest.ASL) also splits on caves (enter /
    // exit, per cave), clothing put on, the found-passenger count, and
    // starts on a hold-to-interact press (the plane meal) or on moving -
    // here the first input instead (T-0282: the ASL could not read input).
    // Each becomes an event, so a segment can split on exactly what a
    // LiveSplit run splits on and the two compare.
    //
    // HOW
    // Polled once a frame, before modules tick, from the same fields the
    // ASL reads - so a split lands in the same frame:
    //   cave-enter-<cave> / cave-exit-<cave>   ActiveAreaInfo._currentCave
    //   cave-enter / cave-exit                 any cave (also fired)
    //   clothing-<id>                          an id new in
    //                                          PlayerClothing._wornClothingItems
    //   passenger-<n> / passenger              PassengerManifest
    //                                          ._foundPassengersIdsCount rose to n
    //   hold-interact                          Input.DelayedActionIsDown rose
    //                                          (the ASL's plane meal start)
    //   first-input                            any input after 0.25 s with none (the
    //                                          rules' "takes control"; at a run mode
    //                                          run's start also an input already held
    //                                          at control, RearmFirstInput): every Rewired
    //                                          action but Esc (pause) and the camera
    //                                          (Mouse X / Mouse Y - stick look too),
    //                                          plus Horizontal / Vertical through
    //                                          Input.GetAxis; not while a cursor
    //                                          shows - menus, the overlay window
    //                                          (v0.24.193; replaces the ASL's velocity
    //                                          start `moving`, T-0282 - a stored
    //                                          `moving` reads as this, TriggerParser)
    //   rope-grab / rope-leave                 a rope climb begins / ends (cave
    //                                          and fishing-stand ropes:
    //                                          RopeClimb.IsOnRope, not every
    //                                          `onRope` - T-0242)
    //   <ride>-start / <ride>-end, and         zipline, sled, glider, cliff climb
    //   ride-start / ride-end                  (RideModes.Current, read at 10 Hz
    //                                          only for 3 s after a ride's enter /
    //                                          exit method ran - AuditWatch marks
    //                                          it; not within 1.5 s of a placement)
    // The game's own event bus (built, crafted, eaten, kills, story ...) is
    // raised from Game/AuditWatch's one postfix; names in Data/BusEvents.
    // <cave> is the game's CaveNames value in lower case (cave01 ...
    // cave10, hellcave, snowcave, underwatercave, underwatercave2/3).
    // NotInCaves is the surface AND the endgame lab: the ASL never splits
    // on the lab, and neither does this.
    //
    // Unlike the ASL, a cave-to-cave change (no surface between) fires the
    // exit and the enter - a superset, the same frame.
    //
    // A crawl / climb cave mouth (activateCave: cave 6's, cave 1's ...)
    // sets the cave on Take and snaps the player to the mouth the same
    // frame - a jump, but the game's own walk through, so it counts while
    // the cave-mouth action runs (RopeClimb.IsEnteringCave; T-0242: cave 6
    // logged no enter). Rope mouths (CaveTriggers) never snap.
    //
    // A new component (a save load) re-reads the state without firing, so
    // loading a save in a cave is not an "enter". Teleports and restores
    // can change the cave; a run arms after its spot is placed, so those
    // events are skipped (PracticeRunModule.ArmRun).
    //
    // first-input and hold-interact are not logged (they would fill the log);
    // the rest log a `Game event:` line like the endgame ones.
    // ------------------------------------------------------------------
    public sealed class WorldEvents
    {
        // The names are Data/EventNames' (pure: a category's end is checked
        // against them, T-0536).
        public const string CaveEnter = EventNames.CaveEnter;
        public const string CaveExit = EventNames.CaveExit;
        public const string Clothing = EventNames.Clothing;
        public const string Passenger = EventNames.Passenger;
        public const string HoldInteract = EventNames.HoldInteract;
        public const string FirstInput = EventNames.FirstInput;
        public const string RopeGrab = EventNames.RopeGrab;
        public const string RopeLeave = EventNames.RopeLeave;

        /// Rewired actions that never start a run (author 2026-10-10: any
        /// input but the pause menu and the camera). Mouse X / Mouse Y are
        /// the look axes (Input.GetAxis in MouseLook.LookRotation - IL);
        /// Esc opens the pause menu (PlayerInventory.Update - IL).
        private static readonly string[] NotAStart = { "Esc", "Mouse X", "Mouse Y" };

        /// CaveNames order (Cave01 = 0, NotInCaves = -1), with the ASL's
        /// labels. The enum is read by name, so this is display only.
        /// The cave ids, in the game's order (the editor's cave picker).
        public static string[] CaveIdList { get { return (string[])CaveIds.Clone(); } }

        /// "Cave 6 - Lawyer Cave" for "cave06"; null when unknown.
        public static string CaveLabel(string id)
        {
            int at = Array.IndexOf(CaveIds, id);
            return at >= 0 ? EventNames.CaveLabels[at] : null;
        }

        private static readonly string[] CaveIds = EventNames.Caves;

        private readonly ManualLogSource _log;
        private bool _resolved;
        private string _status = "not resolved";

        private FieldInfo _areaInfo, _cave;               // LocalPlayer.ActiveAreaInfo._currentCave
        private FieldInfo _clothing, _worn;               // LocalPlayer.Clothing._wornClothingItems
        private FieldInfo _manifest, _found;              // LocalPlayer.PassengerManifest._foundPassengersIdsCount
        private FieldInfo _delayedDown;                   // Input.DelayedActionIsDown (static)
        private FieldInfo _finishLoad;                    // Scene.FinishGameLoad (static)
        // The value-type reads above as delegates: read every frame, the
        // reflection reads boxed each answer (FastField).
        private Func<bool> _finishLoadGet, _delayedDownGet;
        private Func<object, int> _caveGet, _foundGet;

        // CaveNames value -> CaveIds index, built from the enum's names.
        private readonly Dictionary<int, int> _caveIndex = new Dictionary<int, int>();

        private UnityEngine.Object _areaOwner, _clothingOwner, _manifestOwner;
        private string _lastCave;                         // null = surface / unknown
        private int _caveAt = -1;

        /// The game's current cave at the last look, once a frame ("" = none). A cave door changes the
        /// game's own as its walk begins; this still has the one before (MoveWatch.CaveWasId).
        public static string PolledCaveId = "";

        // Where the first death puts the runner: `SetCurrentCave(1)` in PlayerStats.KillPlayer (IL).
        public const string CaptureCave = "cave02";
        private int _deathsMoved;
        /// First deaths that have put the runner in Cave 2, since startup, and the cave the last one
        /// took them from (null: the surface).
        public static int Captures { get; private set; }
        public static string CapturedFrom { get; private set; }

        /// Index in EventNames.Caves of the cave the game says the player is in, -1 for none /
        /// unknown (as of this frame's poll; read by Core/PerfFeed, T-0953).
        public int CurrentCaveIndex { get { return Live ? _caveAt : -1; } }
        private readonly List<int> _lastWorn = new List<int>();
        private int _lastFound = -1;
        private bool _lastDelayed;
        private Vector3 _lastPos;
        private bool _hasLastPos;
        private bool _jumped;                             // a placement this frame

        private MethodInfo _getAxis;                      // static Input.GetAxis(string)
        private FieldInfo _rewiredPlayer;                 // static Input.player (Rewired.Player)
        private MethodInfo _button;                       // Player.GetButton(int)
        private PropertyInfo _mapping;                    // static ReInput.mapping
        private PropertyInfo _actions;                    // MappingHelper.Actions
        private int[] _startActions;                      // every action id but NotAStart
        // Bound once (the player object again if it changes): Invoke boxed
        // every frame's answers.
        private Func<string, float> _axis;
        private Func<int, bool> _held;
        private object _heldFor;
        // When first-input fires: the edge logic (Data/FirstInputGate, tested).
        private readonly FirstInputGate _firstInput = new FirstInputGate();
        // What a practice spot's first input is not (Data/InputGuard, tested);
        // off for run mode's own start.
        private readonly InputGuard _guard = new InputGuard();
        private bool _guarded;
        private KeyCode _launchKey;
        private int _rope = -1;                           // -1 unknown, 0 off, 1 on
        private string _ride;                             // null = not read since a load
        private bool _rideWasDirty;
        private float _nextRideRead, _lastJumpAt = -10f;

        private const float RideReadEvery = 0.1f;
        /// A ride change this soon after a placement is the placement's
        /// (Go / tp end a ride, a restore puts one back), not the runner's.
        private const float RideAfterJump = 1.5f;

        /// The game is loaded and in play (not the title screen, not a
        /// load) as of this frame's Tick - AuditWatch raises the bus's
        /// events only then.
        public static bool Live { get; private set; }

        /// A move this far in one frame is a placement (teleport, restore,
        /// restart), not running (v0.24.188).
        private const float JumpDistance = 2f;

        public WorldEvents(ManualLogSource log)
        {
            _log = log;
        }

        /// "caves, clothing, passengers, starts" or what is missing.
        public string Status { get { return _status; } }

        private void Resolve()
        {
            if (_resolved) return;
            _resolved = true;

            const BindingFlags any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            Type area = GameBridge.FindGameType("TheForest.Player.ActiveAreaInfo");
            Type clothing = GameBridge.FindGameType("TheForest.Player.Clothing.PlayerClothing");
            Type input = GameBridge.FindGameType("TheForest.Utils.Input");
            Type scene = GameBridge.FindGameType("TheForest.Utils.Scene");

            if (local != null)
            {
                _areaInfo = local.GetField("ActiveAreaInfo", any);
                _clothing = local.GetField("Clothing", any);
                _manifest = local.GetField("PassengerManifest", any);
            }
            if (area != null) _cave = area.GetField("_currentCave", any);
            if (_cave != null && _cave.FieldType.IsEnum)
            {
                Array values = Enum.GetValues(_cave.FieldType);
                for (int i = 0; i < values.Length; i++)
                {
                    object v = values.GetValue(i);
                    int at = Array.IndexOf(CaveIds, v.ToString().ToLowerInvariant());
                    if (at >= 0) _caveIndex[Convert.ToInt32(v)] = at;
                }
            }
            if (clothing != null) _worn = clothing.GetField("_wornClothingItems", any);
            if (_manifest != null) _found = _manifest.FieldType.GetField("_foundPassengersIdsCount", any);
            if (input != null) _delayedDown = input.GetField("DelayedActionIsDown", any);
            if (input != null)
            {
                _getAxis = input.GetMethod("GetAxis", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(string) }, null);
                _rewiredPlayer = input.GetField("player", any);
                if (_rewiredPlayer != null)
                {
                    _button = _rewiredPlayer.FieldType.GetMethod("GetButton", new[] { typeof(int) });
                    Type reInput = _rewiredPlayer.FieldType.Assembly.GetType("Rewired.ReInput", false);
                    if (reInput != null) _mapping = reInput.GetProperty("mapping", BindingFlags.Static | BindingFlags.Public);
                    if (_mapping != null) _actions = _mapping.PropertyType.GetProperty("Actions", BindingFlags.Instance | BindingFlags.Public);
                }
            }
            if (scene != null) _finishLoad = scene.GetField("FinishGameLoad", any);
            _finishLoadGet = FastField.Static<bool>(_finishLoad);
            _delayedDownGet = FastField.Static<bool>(_delayedDown);
            _caveGet = FastField.Instance<int>(_cave);
            _foundGet = FastField.Instance<int>(_found);

            List<string> missing = new List<string>();
            if (_areaInfo == null || _cave == null || _caveIndex.Count != CaveIds.Length) missing.Add("caves");
            if (_clothing == null || _worn == null) missing.Add("clothing");
            if (_manifest == null || _found == null) missing.Add("passengers");
            if (_delayedDown == null) missing.Add(HoldInteract);
            if (_getAxis == null || _button == null || _actions == null) missing.Add(FirstInput);
            _status = missing.Count == 0 ? "caves, clothing, passengers, starts"
                                         : "missing: " + string.Join(", ", missing.ToArray());
            _log.LogInfo("WorldEvents: " + _status + ".");
        }

        /// Once a frame, after GameEvents.Tick, before modules tick.
        public void Tick(PlayerRef player)
        {
            Resolve();
            Live = false;
            if (PlayerRef.AtTitleScreen) { Forget(); return; }
            if (_finishLoad != null)
            {
                bool loaded;
                try { loaded = _finishLoadGet(); }
                catch (Exception) { loaded = true; }
                if (!loaded) { Forget(); return; }
            }
            Live = true;

            CheckJump(player);
            try { PollCave(); } catch (Exception) { }
            try { PollClothing(); } catch (Exception) { }
            try { PollPassengers(); } catch (Exception) { }
            try { PollHold(); } catch (Exception) { }
            try { PollInput(); } catch (Exception) { }
            try { PollRope(); } catch (Exception) { }
            try { PollRide(); } catch (Exception) { }
        }

        // Title screen / loading: the next reading is a baseline.
        private void Forget()
        {
            _areaOwner = null;
            _clothingOwner = null;
            _manifestOwner = null;
            _lastDelayed = false;
            _hasLastPos = false;
            _firstInput.Forget();
            _guard.Forget();
            _rope = -1;
            _ride = null;
            _rideWasDirty = false;
        }

        private void PollCave()
        {
            if (_areaInfo == null || _cave == null) return;
            UnityEngine.Object owner = _areaInfo.GetValue(null) as UnityEngine.Object;
            if (owner == null) { _areaOwner = null; _caveAt = -1; PolledCaveId = ""; return; }

            int at;
            string now = _caveIndex.TryGetValue(_caveGet(owner), out at) ? CaveIds[at] : null;
            _caveAt = now != null ? at : -1;
            PolledCaveId = now ?? "";

            if (!ReferenceEquals(owner, _areaOwner))
            {
                _areaOwner = owner;
                _lastCave = now;
                return;
            }
            if (now == _lastCave) return;

            string was = _lastCave;
            _lastCave = now;
            // A teleport / restore changed it (v0.24.193: a Go sets the
            // spot's cave): not walking through a cave mouth. The mouth's
            // own snap is (T-0242).
            if (_jumped && !RopeClimb.IsEnteringCave())
            {
                // The first death's own: no event either (the runner entered nothing, a split would
                // fire), but a run's track keeps it (T-2297).
                if (now == CaptureCave && DeathHooks.Deaths != _deathsMoved && DeathHooks.LastKind == DeathKind.Capture && DeathHooks.LastAction == DeathAction.Normal)
                {
                    _deathsMoved = DeathHooks.Deaths;
                    CapturedFrom = was;
                    Captures++;
                }
                return;
            }
            if (was != null)
            {
                GameEvents.RecordWorld(CaveExit + "-" + was, null, true);
                GameEvents.RecordWorld(CaveExit, was, true, true);
            }
            if (now != null)
            {
                GameEvents.RecordWorld(CaveEnter + "-" + now, null, true);
                GameEvents.RecordWorld(CaveEnter, now, true, true);
            }
        }

        private void PollClothing()
        {
            if (_clothing == null || _worn == null) return;
            UnityEngine.Object owner = _clothing.GetValue(null) as UnityEngine.Object;
            if (owner == null) { _clothingOwner = null; return; }

            List<int> worn = _worn.GetValue(owner) as List<int>;
            if (worn == null) return;

            bool baseline = !ReferenceEquals(owner, _clothingOwner);
            _clothingOwner = owner;

            if (!baseline)
            {
                for (int i = 0; i < worn.Count; i++)
                {
                    int id = worn[i];
                    if (_lastWorn.Contains(id)) continue;
                    GameEvents.RecordWorld(Clothing + "-" + id, ClothingName(id), true);
                }
            }

            if (baseline || !SameItems(worn, _lastWorn))
            {
                _lastWorn.Clear();
                _lastWorn.AddRange(worn);
            }
        }

        private static bool SameItems(List<int> a, List<int> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private void PollPassengers()
        {
            if (_manifest == null || _found == null) return;
            UnityEngine.Object owner = _manifest.GetValue(null) as UnityEngine.Object;
            if (owner == null) { _manifestOwner = null; return; }

            int found = _foundGet(owner);
            if (!ReferenceEquals(owner, _manifestOwner))
            {
                _manifestOwner = owner;
                _lastFound = found;
                return;
            }
            if (found == _lastFound) return;

            bool rose = found > _lastFound;
            _lastFound = found;
            if (!rose) return;
            GameEvents.RecordWorld(Passenger + "-" + found, null, true);
            GameEvents.RecordWorld(Passenger, found.ToString(), true, true);
        }

        private void PollHold()
        {
            if (_delayedDown == null) return;
            bool down = _delayedDownGet();
            if (down && !_lastDelayed) GameEvents.RecordWorld(HoldInteract, null, false);
            _lastDelayed = down;
        }

        // A move this far in one frame is a placement; read before the polls.
        private void CheckJump(PlayerRef player)
        {
            _jumped = false;
            if (player == null || !player.Found) return;
            Vector3 pos = player.Transform.position;
            _jumped = _hasLastPos && (pos - _lastPos).sqrMagnitude > JumpDistance * JumpDistance;
            _lastPos = pos;
            _hasLastPos = true;
        }

        /// The first-input reader is bound (Rewired actions, GetAxis): what
        /// the restart hold (T-0497) needs to be able to end.
        public bool InputReaderReady
        {
            get { return Live && _getAxis != null && _button != null && _actions != null; }
        }

        /// A gameplay input is held this frame - the same list as the
        /// first-input event. False with a cursor on screen (a menu, the
        /// overlay window). Read raw, so it works while the player is held
        /// by the restart hold (no Menu key map then, ModuleHost).
        public bool AnyInputNow()
        {
            if (!InputReaderReady || Cursor.visible) return false;
            try { return ReadActive(); }
            catch (Exception) { return false; }
        }

        private bool ReadActive()
        {
            if (_axis == null) _axis = (Func<string, float>)Delegate.CreateDelegate(typeof(Func<string, float>), _getAxis);
            object p = _rewiredPlayer.GetValue(null);
            if (p != null && !ReferenceEquals(p, _heldFor))
            {
                _heldFor = p;
                _held = (Func<int, bool>)Delegate.CreateDelegate(typeof(Func<int, bool>), p, _button);
            }
            if (_startActions == null && p != null) _startActions = StartActions();
            bool active = false;
            if (p != null && _held != null && _startActions != null && !(_guarded && _guard.MovementOnly))
                for (int i = 0; i < _startActions.Length && !active; i++) active = _held(_startActions[i]);
            if (!active) active = Mathf.Abs(_axis("Horizontal")) > 0.1f || Mathf.Abs(_axis("Vertical")) > 0.1f;
            return active;
        }

        // The first input after a pause: what the rules call taking control.
        // A cursor on screen (a menu, the overlay window) means the input is
        // not the game's - and the overlay's clicks must not start a run.
        // Horizontal / Vertical also go through Input.GetAxis, which the
        // bridge's injected input reaches (Rewired by id does not).
        private void PollInput()
        {
            if (_getAxis == null || _button == null || _actions == null) return;
            if (_guarded) _guard.Update(Cursor.visible, Input.anyKey, Input.anyKeyDown, LaunchDown);
            bool blocked = _jumped || Cursor.visible;
            bool active = !blocked && ReadActive();
            if (_firstInput.Update(active, blocked, Time.unscaledTime))
                GameEvents.RecordWorld(FirstInput, null, false);
        }

        /// Run mode armed a run's clock at control (T-0536): an input that
        /// is down on the next reading fires `first-input`, so a key held
        /// through the load starts the clock in the first frame of control
        /// instead of never (FirstInputGate.Rearm). Call after the arming
        /// (the timer took the events so far as past): the run start's
        /// callback runs before this reader's Tick in the frame
        /// (Plugin.Update), so the event lands in the control frame itself.
        public void RearmFirstInput()
        {
            _guarded = false;
            _firstInput.Rearm();
        }

        /// A practice spot was placed (T-1346). `launchKey`: the key that did
        /// it (None: another way) - while it is still down only movement is a
        /// first input, the same for a click or key still down from a menu
        /// (Data/InputGuard); also what the restart hold ends on.
        public void SpotPlaced(KeyCode launchKey)
        {
            _guarded = true;
            _launchKey = launchKey;
            _guard.Placed(LaunchDown);
        }

        /// The placed spot starts on the first input: the next input down
        /// fires it, held through the placement or not, and it stays primed
        /// until one has. Call after the arming.
        public void AwaitFirstInput()
        {
            _firstInput.Rearm(true);
        }

        private bool LaunchDown { get { return _launchKey != KeyCode.None && Input.GetKey(_launchKey); } }

        // Every Rewired action's id but the camera's and the pause menu's,
        // read once Rewired has its actions (null until then: tried again).
        private int[] StartActions()
        {
            object mapping = _mapping.GetValue(null, null);
            System.Collections.IEnumerable list = mapping != null ? _actions.GetValue(mapping, null) as System.Collections.IEnumerable : null;
            if (list == null) return null;
            List<int> ids = new List<int>();
            List<string> skipped = new List<string>();
            PropertyInfo idProp = null, nameProp = null;
            foreach (object a in list)
            {
                if (a == null) continue;
                if (idProp == null) { idProp = a.GetType().GetProperty("id"); nameProp = a.GetType().GetProperty("name"); }
                if (idProp == null || nameProp == null) return null;
                string name = nameProp.GetValue(a, null) as string;
                if (Array.IndexOf(NotAStart, name) >= 0) { skipped.Add(name); continue; }
                ids.Add((int)idProp.GetValue(a, null));
            }
            if (ids.Count == 0) return null;
            _log.LogInfo("WorldEvents: first-input reads " + ids.Count + " input actions (not " + string.Join(", ", skipped.ToArray()) + ").");
            return ids.ToArray();
        }

        private void PollRope()
        {
            int on = RopeClimb.IsOnRope() ? 1 : 0;
            if (_rope >= 0 && on != _rope) GameEvents.RecordWorld(on == 1 ? RopeGrab : RopeLeave, null, true);
            _rope = on;
        }

        // Read once after a load, then only while a ride's enter / exit
        // method ran in the last 3 s (and once after): the zipline's flag
        // is set later, in its StickToZipLine routine.
        private void PollRide()
        {
            float now = Time.unscaledTime;
            if (_jumped) _lastJumpAt = now;
            bool dirty = now < AuditWatch.RideDirtyUntil;
            if (_ride != null)
            {
                if (!dirty && !_rideWasDirty) return;
                _rideWasDirty = dirty;
                if (dirty && now < _nextRideRead) return;
            }
            _nextRideRead = now + RideReadEvery;

            string ride = RideModes.Current() ?? "";
            if (_ride == null) { _ride = ride; return; }
            if (ride == _ride) return;
            string was = _ride;
            _ride = ride;
            if (now - _lastJumpAt < RideAfterJump || PlayerRef.JustPlaced) return;

            if (was.Length > 0)
            {
                GameEvents.RecordWorld(BusEvents.RideEvent(was, false), null, true);
                GameEvents.RecordWorld(BusEvents.RideEnd, was, false, true);
            }
            if (ride.Length > 0)
            {
                GameEvents.RecordWorld(BusEvents.RideEvent(ride, true), null, true);
                GameEvents.RecordWorld(BusEvents.RideStart, ride, false, true);
            }
        }

        // ------------------------------------------------------------------
        // Names for the segment editor.

        /// Every cave event, in cave order: enter, exit per cave; then any.
        public static string[] CaveEvents()
        {
            List<string> all = new List<string>();
            for (int i = 0; i < CaveIds.Length; i++)
            {
                all.Add(CaveEnter + "-" + CaveIds[i]);
                all.Add(CaveExit + "-" + CaveIds[i]);
            }
            all.Add(CaveEnter);
            all.Add(CaveExit);
            return all.ToArray();
        }

        public static string[] PassengerEvents()
        {
            string[] all = new string[EventNames.Passengers + 1];
            all[0] = Passenger;
            for (int n = 1; n <= EventNames.Passengers; n++) all[n] = Passenger + "-" + n;
            return all;
        }

        /// clothing-<id> for every item in the game's clothing database.
        public static string[] ClothingEvents()
        {
            List<string> all = new List<string>();
            try
            {
                Array items = ClothingItems();
                if (items != null)
                    for (int i = 0; i < items.Length; i++)
                    {
                        int id = ClothingId(items.GetValue(i));
                        if (id > 0) all.Add(Clothing + "-" + id);
                    }
            }
            catch (Exception) { }
            return all.ToArray();
        }

        // A cave's name in the event picker: an underwater one's "(blueprint cave)" has no room there (T-2884).
        private static string CaveWords(int i)
        {
            string name = EventNames.CaveLabels[i];
            int at = name.IndexOf(" (blueprint cave)", StringComparison.Ordinal);
            return at < 0 ? name : name.Substring(0, at);
        }

        public static string LabelFor(string evt)
        {
            if (evt == null) return null;
            string e = evt.ToLowerInvariant();

            if (e == CaveEnter) return "Entered any cave";
            if (e == CaveExit) return "Left any cave";
            for (int i = 0; i < CaveIds.Length; i++)
            {
                if (e == CaveEnter + "-" + CaveIds[i]) return "Entered " + CaveWords(i);
                if (e == CaveExit + "-" + CaveIds[i]) return "Left " + CaveWords(i);
            }

            if (e == Passenger) return "Found a passenger (any)";
            if (e.StartsWith(Passenger + "-"))
            {
                int n;
                if (int.TryParse(e.Substring(Passenger.Length + 1), out n) && n > 0)
                    return "Passengers found: " + n;
            }

            if (e.StartsWith(Clothing + "-"))
            {
                int id;
                if (int.TryParse(e.Substring(Clothing.Length + 1), out id))
                {
                    string name = ClothingName(id);
                    return "Put on " + (name ?? "clothing item " + id);
                }
            }

            if (e == "autosplit") return "Next autosplit (LiveSplit import)";
            if (e == HoldInteract) return "Hold to interact (plane meal)";
            if (e == FirstInput) return "First input (not the camera or Esc)";   // any key, button or movement (author 2026-10-10)
            if (e == RopeGrab) return "Grabbed a cave rope";
            if (e == RopeLeave) return "Let go of a cave rope";
            return BusEvents.LabelFor(e);
        }

        // The game's clothing database (a ScriptableObject, loaded with the
        // game - readable at the title screen too).
        private static FieldInfo _dbInstance, _dbItems, _itemId, _itemName;

        public static Array ClothingItems()
        {
            if (_dbItems == null)
            {
                Type db = GameBridge.FindGameType("TheForest.Player.Clothing.ClothingItemDatabase");
                if (db == null) return null;
                const BindingFlags any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                _dbInstance = db.GetField("_instance", any);
                _dbItems = db.GetField("_items", any);
                if (_dbInstance == null || _dbItems == null) { _dbItems = null; return null; }
            }
            object inst = _dbInstance.GetValue(null);
            return inst == null ? null : _dbItems.GetValue(inst) as Array;
        }

        private static int ClothingId(object item)
        {
            if (item == null) return 0;
            if (_itemId == null)
            {
                const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                _itemId = item.GetType().GetField("_id", any);
                _itemName = item.GetType().GetField("_displayName", any);
            }
            return _itemId == null ? 0 : (int)_itemId.GetValue(item);
        }

        /// "Red Beanie" from the game's "RED BEANIE", or null.
        public static string ClothingName(int id)
        {
            try
            {
                Array items = ClothingItems();
                if (items == null) return null;
                for (int i = 0; i < items.Length; i++)
                {
                    object item = items.GetValue(i);
                    if (ClothingId(item) != id || _itemName == null) continue;
                    string raw = _itemName.GetValue(item) as string;
                    return string.IsNullOrEmpty(raw) ? null : TitleCase(raw);
                }
            }
            catch (Exception) { }
            return null;
        }

        private static string TitleCase(string s)
        {
            char[] c = s.ToLowerInvariant().ToCharArray();
            bool start = true;
            for (int i = 0; i < c.Length; i++)
            {
                if (start && char.IsLetter(c[i])) c[i] = char.ToUpperInvariant(c[i]);
                start = c[i] == ' ' || c[i] == '-' || c[i] == '(';
            }
            return new string(c);
        }
    }
}
