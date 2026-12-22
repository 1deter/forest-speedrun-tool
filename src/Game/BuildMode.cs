using System;
using System.Reflection;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The blueprint in the hands across a restore (runners sxczurass and
    // maks): a Quick load kept whatever blueprint was out, and a capture
    // taken with one out never brought it back.
    //
    // Build mode is not in the save: the held ghost is a plain clone under
    // player/.../Build/BuildingPlacerClose, and Create keeps CreateMode,
    // _currentBlueprint and _currentGhost. A Full load clears it with the
    // scene; a Quick load leaves it alone (bridge, v0.24.47).
    //
    // WHAT (IL): Create.CancelPlace - the game's own put-away (also called
    // by PlayerStats.KillPlayer): destroys the ghost, ClearReferences(true)
    // (placer off, HUD icons shut, RestoreEquipement, CanJump), CreateMode
    // off. Create.CreateBuilding(BuildingTypes) - what picking a page in
    // the book and the console's blueprint command call: instantiates the
    // ghost under the placer, CreateMode on, EquipPreviousUtility.
    //
    // The stray rotate icon (runner maks, v0.24.84: a custom wall
    // blueprint pulled out by a Quick load after a wall was placed showed
    // the generic place / rotate icons over the wall's own). CreateBuilding
    // sets Create.LockPlace, so Create.Update skips a frame before
    // Grabber.ShowPlace (generic place + rotate icons, run once while
    // ShownPlace is false - placing a building resets it). An architect
    // hides those icons one frame after its Awake (WallArchitect.
    // DelayedAwake: yield null, Grabber.ClosePlace). The book's click
    // comes before Create.Update, so the game's order holds; the restore's
    // pull-out runs in a coroutine, after every Update, so the architect
    // closed first and ShowPlace came a frame later and stayed. LockPlace
    // only swallows the click that picked the page; a restore has none,
    // so it is cleared and ShowPlace runs before the architect's close.
    //
    // The missing place / rotate icons (T-1067). CancelPlace hides them
    // (ClearReferences: Grabber.ClosePlace) but leaves ShownPlace true; only
    // placing a building and opening the book write it false (IL). In the
    // game a blueprint always comes from the book; a restore's does not, so
    // it is written here - as for LockPlace, before the next Create.Update.
    // ------------------------------------------------------------------
    public static class BuildMode
    {
        private static FieldInfo _create;        // static LocalPlayer.Create
        private static FieldInfo _mode;          // Create.CreateMode
        private static FieldInfo _ghost;         // Create._currentGhost
        private static FieldInfo _blueprint;     // Create._currentBlueprint
        private static FieldInfo _type;          // BuildingBlueprint._type
        private static FieldInfo _lockPlace;     // Create.LockPlace
        private static FieldInfo _shownPlace;    // Create.ShownPlace
        private static MethodInfo _cancel;       // Create.CancelPlace()
        private static MethodInfo _build;        // Create.CreateBuilding(BuildingTypes)
        private static Type _types;              // BuildingTypes
        private static bool _resolved;

        /// The blueprint out now (a BuildingTypes name), "" for none.
        public static string Capture()
        {
            try
            {
                object create;
                if (!Live(out create)) return "";
                return Current(create);
            }
            catch (Exception) { return ""; }
        }

        /// Puts the blueprint away when one is out. Says what it did; ""
        /// when none was out.
        public static string PutAway()
        {
            try
            {
                object create;
                if (!Live(out create)) return "";
                string was = Current(create);
                // T-0987: the overlay / pause puts CreateMode down without destroying the
                // ghost (bridge, 2026-12-20), so the held ghost counts too.
                bool ghost = _ghost != null && IsSet(_ghost.GetValue(create));
                if (!Data.PutAwayGuard.Needed((bool)_mode.GetValue(create), ghost)) return "";
                _cancel.Invoke(create, null);
                return "put the blueprint" + (was.Length > 0 ? " (" + was + ")" : "") + " away";
            }
            catch (Exception ex)
            {
                return "putting the blueprint away failed: " + (ex.InnerException ?? ex).Message;
            }
        }

        /// Pulls out the captured blueprint; "" when `type` is empty.
        public static string PullOut(string type)
        {
            if (string.IsNullOrEmpty(type)) return "";
            try
            {
                object create;
                if (!Live(out create)) return "blueprint " + type + " not pulled out: no player";
                if (Current(create) == type) return "blueprint " + type + " already out";
                if ((bool)_mode.GetValue(create)) _cancel.Invoke(create, null);
                object value;
                try { value = Enum.Parse(_types, type, false); }
                catch (Exception) { return "blueprint " + type + " not pulled out: unknown to this game version"; }
                _build.Invoke(create, new object[] { value });
                if (_lockPlace != null) _lockPlace.SetValue(create, false);
                if (_shownPlace != null) _shownPlace.SetValue(create, false);
                return Current(create) == type ? "blueprint " + type + " pulled out"
                                               : "blueprint " + type + " not pulled out (the game refused it)";
            }
            catch (Exception ex)
            {
                return "pulling out blueprint " + type + " failed: " + (ex.InnerException ?? ex).Message;
            }
        }

        private static bool IsSet(object o)
        {
            if (o == null) return false;
            UnityEngine.Object u = o as UnityEngine.Object;
            return !(u == null && o is UnityEngine.Object);
        }

        private static string Current(object create)
        {
            if (!(bool)_mode.GetValue(create)) return "";
            object bp = _blueprint.GetValue(create);
            return bp == null ? "" : Convert.ToString(_type.GetValue(bp));
        }

        private static bool Live(out object create)
        {
            create = null;
            if (!Resolve()) return false;
            create = _create.GetValue(null);
            // Unity's fake null: a destroyed Create after a load.
            UnityEngine.Object o = create as UnityEngine.Object;
            return create != null && !(o == null);
        }

        private static bool Resolve()
        {
            if (_resolved) return _build != null;
            _resolved = true;
            const BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            Type create = GameBridge.FindGameType("TheForest.Buildings.Creation.Create");
            Type blueprint = GameBridge.FindGameType("TheForest.Buildings.Creation.BuildingBlueprint");
            _types = GameBridge.FindGameType("TheForest.Buildings.Creation.BuildingTypes");
            if (local == null || create == null || blueprint == null || _types == null) return false;

            _create = local.GetField("Create", stat);
            _mode = create.GetField("CreateMode", inst);
            _blueprint = create.GetField("_currentBlueprint", inst);
            _type = blueprint.GetField("_type", inst);
            _ghost = create.GetField("_currentGhost", inst);   // null: PutAway falls back to the mode flag
            _lockPlace = create.GetField("LockPlace", inst);
            _shownPlace = create.GetField("ShownPlace", inst);
            _cancel = create.GetMethod("CancelPlace", inst, null, Type.EmptyTypes, null);
            MethodInfo build = create.GetMethod("CreateBuilding", inst, null, new[] { _types }, null);

            if (_create == null || _mode == null || _blueprint == null || _type == null || _cancel == null) return false;
            _build = build;
            return _build != null;
        }
    }
}
