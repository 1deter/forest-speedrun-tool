using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A rope climb: the reads the run file needs (WorldEvents' rope grab /
    // leave, the cave-mouth crawl). Capturing, leaving and putting one
    // back is the practice file's Game/RopeTools (T-0474).
    //
    // A rope climb (cave entrances like cave 4's), put back as captured
    // (runner maks: a start state taken on the cave 4 rope shot him into
    // the air on every restart).
    //
    // The save does not hold the climb. On a rope the player's body is
    // kinematic and ignores the rock around the hole; a restore after
    // leaving the rope put a free body at the captured spot, inside the
    // rock, and physics threw it out at ~48 m/s (bridge, 2026-09-26). A
    // teleport did not end a climb either (`onRope` stayed set).
    //
    // WHAT (IL): the climb starts with activateClimbTop.Update sending
    // `enterClimbRopeTop(<its transform>)` to LocalPlayer.SpecialActions
    // (PlayerClimbRopeAction), which records `_currentRopeRoot` (the
    // rope's parent). The whole exit is playerAnimatorControl.exitClimbMode
    // (body back to physics, FSM bools, then `resetClimbRope`). A restore
    // made while on the rope keeps the player on the rope (bridge), so the
    // rope is entered before the restore runs.
    //
    // Entered from the BOTTOM, the height put back after the grab (T-0065,
    // bridge 2026-10-18): enterClimbRopeTop's climb-over-the-edge animation
    // slides the body down by root motion and stickToRope then pins it to
    // the top (Cave 10: captured at y 35, held at 51; near the bottom it
    // slid into the ground and stuck there). enterClimbRope keeps the
    // body's y every frame; its grab lifts it ~0.8 m, so HoldHeight sets
    // the captured spot again once the climb idles. Built Climbing Ropes
    // all share the path `RopeBuilt(Clone)`: the rope is picked by path
    // AND nearest the captured spot.
    //
    // `onRope` is not only ropes (IL, T-0242): cliff climbs, the cave-mouth
    // crawl (playerEnterCaveAction.doCave) and the keypad door, artifact,
    // Goodbye Timmy and drag-away cutscenes set it too. A rope climb is
    // `onRope` with the rope action's `_currentRopeRoot` set (both enters
    // set it, resetClimbRope clears it).
    // ------------------------------------------------------------------
    public static class RopeClimb
    {
        private static FieldInfo _animControl;    // static LocalPlayer.AnimControl
        private static FieldInfo _specialActions; // static LocalPlayer.SpecialActions (GameObject)
        private static FieldInfo _onRope;         // playerAnimatorControl.onRope
        private static Func<object, bool> _onRopeGet;   // the same, read without boxing (every frame)
        private static Func<object, bool> _enteringCaveGet; // playerAnimatorControl.enteringACave (null if missing)
        private static MethodInfo _exit;          // playerAnimatorControl.exitClimbMode() (resolved as the gate; RopeTools calls it)
        private static Type _ropeAction;          // PlayerClimbRopeAction
        private static FieldInfo _ropeRoot;       // PlayerClimbRopeAction._currentRopeRoot
        private static MethodInfo _enterTop;      // PlayerClimbRopeAction.enterClimbRopeTop(Transform)
        private static Type _climbTop;            // activateClimbTop
        private static bool _resolved;

        /// On a rope now (WorldEvents' rope-grab / rope-leave) - not a cliff
        /// climb, a cave mouth or a cutscene, which set `onRope` too.
        public static bool IsOnRope()
        {
            try
            {
                if (!OnRope()) return false;
                Component action = Action();
                return action != null && _ropeRoot.GetValue(action) as Transform != null;
            }
            catch (Exception) { return false; }
        }

        /// The game's cave-mouth crawl / climb is running
        /// (playerEnterCaveAction.doCave sets `enteringACave` for its whole
        /// length, entering and leaving). It snaps the player to the mouth's
        /// enter / exit spot the frame it sets the cave (bridge: 9 m at
        /// cave 6), which is not a teleport. The rope enters set the flag
        /// too and only resetClimbRope clears it, so a rope climb is not a
        /// cave mouth (a restore onto a rope must stay a placement).
        public static bool IsEnteringCave()
        {
            try
            {
                if (!Resolve() || _enteringCaveGet == null) return false;
                object anim = _animControl.GetValue(null) as UnityEngine.Object;
                return anim != null && _enteringCaveGet(anim) && !IsOnRope();
            }
            catch (Exception) { return false; }
        }

        /// `onRope` set: a rope, a cliff climb, a cave mouth or a cutscene
        /// (RopeTools.Leave ends any of them with the game's exit).
        public static bool OnRope()
        {
            if (!Resolve()) return false;
            object anim = _animControl.GetValue(null) as UnityEngine.Object;
            return anim != null && _onRopeGet(anim);
        }

        /// The player's PlayerClimbRopeAction; null when none (or not resolved).
        public static Component Action()
        {
            if (!Resolve()) return null;
            GameObject go = _specialActions.GetValue(null) as GameObject;
            return go != null ? go.GetComponent(_ropeAction) : null;
        }

        /// The rope the player's climb is on (`_currentRopeRoot`); null when none.
        public static Transform RopeRoot()
        {
            Component action = Action();
            return action != null ? _ropeRoot.GetValue(action) as Transform : null;
        }

        private static bool Resolve()
        {
            if (_resolved) return _enterTop != null;
            _resolved = true;
            const BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            Type anim = GameBridge.FindGameType("playerAnimatorControl");
            _ropeAction = GameBridge.FindGameType("TheForest.Player.Actions.PlayerClimbRopeAction");
            _climbTop = GameBridge.FindGameType("activateClimbTop");
            if (local == null || anim == null || _ropeAction == null || _climbTop == null) return false;
            _animControl = local.GetField("AnimControl", stat);
            _specialActions = local.GetField("SpecialActions", stat);
            _onRope = anim.GetField("onRope", inst);
            _exit = anim.GetMethod("exitClimbMode", inst, null, Type.EmptyTypes, null);
            _ropeRoot = _ropeAction.GetField("_currentRopeRoot", inst);
            MethodInfo enter = _ropeAction.GetMethod("enterClimbRopeTop", inst, null, new[] { typeof(Transform) }, null);
            if (_animControl == null || _specialActions == null || _onRope == null || _exit == null || _ropeRoot == null)
                return false;
            _onRopeGet = FastField.Instance<bool>(_onRope);
            FieldInfo entering = anim.GetField("enteringACave", inst);
            if (entering != null && entering.FieldType == typeof(bool)) _enteringCaveGet = FastField.Instance<bool>(entering);
            _enterTop = enter;
            return _enterTop != null;
        }
    }
}
