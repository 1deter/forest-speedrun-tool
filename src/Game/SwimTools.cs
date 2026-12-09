using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A restore from the water ends the swim without the game's re-equips
    // (T-0572; game-notes *Held items across an in-place restore*).
    //
    // WHY (IL + bridge, v0.24.442): in the water,
    // playerAnimatorControl.Update memorizes both hands, stashes the
    // weapon and sets `waterBlock`; out of it with `waterBlock` set it
    // calls `disableSwimming` (at once when grounded, else Invoke 1.2 s),
    // which ends the swim AND - off a rope - runs
    // `EquipPreviousUtility(false)` and, right hand empty,
    // `EquipPreviousWeapon(false)`. A restore from the water to land is
    // such an exit: the Plane Axe came back beside the spot's blueprint.
    // Seen live: the exit runs during the loader's frames (the first Update
    // after LoadNow moves the player), before the restore's continuation -
    // so ending the swim there alone is too late.
    //
    // WHAT: from the restore's start (Arm, only when a swim is on) to its
    // continuation (Disarm), a prefix holds `onRope` true for each
    // `disableSwimming` call - its only test before the two equips (IL),
    // read nowhere else in it - and a finalizer puts it back. The swim
    // state (animator bools, gravity, Diving, CanJump, the layer fade,
    // waterBlock) ends the game's way. Disarm also ends a swim still on
    // (an exit Invoked for later) the same quiet way. Unarmed, or armed
    // for more than ArmedFor, the game's own exit is untouched.
    // ------------------------------------------------------------------
    public sealed class SwimTools
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const float ArmedFor = 30f;

        private static FieldInfo _animControl;     // static LocalPlayer.AnimControl
        private static FieldInfo _swimming;        // playerAnimatorControl.swimming
        private static FieldInfo _waterBlock;      // playerAnimatorControl.waterBlock
        private static FieldInfo _onRope;          // playerAnimatorControl.onRope
        private static MethodInfo _disable;        // playerAnimatorControl.disableSwimming()
        private static bool _resolved;

        private static bool _hooked;
        private static bool _armed;
        private static float _armedAt;
        private static int _quieted;               // exits made quiet since Arm

        private readonly ManualLogSource _log;
        private Harmony _harmony;
        public string Status { get; private set; }

        public SwimTools(ManualLogSource log)
        {
            _log = log;
            Status = "not installed";
        }

        private static bool Resolve()
        {
            if (!_resolved)
            {
                _resolved = true;
                Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                Type ctrl = GameBridge.FindGameType("playerAnimatorControl");
                if (local != null) _animControl = local.GetField("AnimControl", Any);
                if (ctrl != null)
                {
                    _swimming = ctrl.GetField("swimming", Any);
                    _waterBlock = ctrl.GetField("waterBlock", Any);
                    _onRope = ctrl.GetField("onRope", Any);
                    _disable = ctrl.GetMethod("disableSwimming", Any, null, Type.EmptyTypes, null);
                }
            }
            return _animControl != null && _swimming != null && _waterBlock != null && _onRope != null && _disable != null;
        }

        public void Install(string harmonyId)
        {
            if (!Resolve())
            {
                Status = "types not found (AnimControl:" + (_animControl != null) + " swimming:" + (_swimming != null) +
                         " waterBlock:" + (_waterBlock != null) + " onRope:" + (_onRope != null) + " disableSwimming:" + (_disable != null) + ")";
                _log.LogWarning("SwimTools: " + Status);
                return;
            }
            try
            {
                _harmony = new Harmony(harmonyId + ".swim");
                _harmony.Patch(_disable,
                    prefix: new HarmonyMethod(typeof(SwimTools).GetMethod("DisablePrefix", BindingFlags.Static | BindingFlags.NonPublic)),
                    finalizer: new HarmonyMethod(typeof(SwimTools).GetMethod("DisableFinalizer", BindingFlags.Static | BindingFlags.NonPublic)));
                _hooked = true;
                Status = "hooked";
            }
            catch (Exception ex) { Status = "Harmony: " + ex.Message; }
            _log.LogInfo("SwimTools: " + Status + ".");
        }

        public void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _hooked = false;
        }

        private static MonoBehaviour Control()
        {
            return _animControl.GetValue(null) as MonoBehaviour;
        }

        /// A restore in place starts: armed only when a swim is on.
        public static void Arm()
        {
            _armed = false;
            _quieted = 0;
            try
            {
                if (!Resolve()) return;
                MonoBehaviour c = Control();
                if (c == null) return;
                if (!(bool)_swimming.GetValue(c) && !(bool)_waterBlock.GetValue(c) && !c.IsInvoking("disableSwimming")) return;
                _armed = true;
                _armedAt = Time.realtimeSinceStartup;
            }
            catch (Exception) { }
        }

        /// The restore's continuation: after a restore that worked
        /// (`endSwim`), a swim still on ends quietly too (an exit Invoked
        /// for later is cancelled first). Says what happened; "" when the
        /// restore did not start in a swim.
        public static string Disarm(bool endSwim)
        {
            if (!_armed) return "";
            if (!endSwim) { _armed = false; _quieted = 0; return ""; }
            if (!_hooked)
            {
                _armed = false;
                return "swim: its exit not hooked - the game's re-equips were left on";
            }
            string ended = "";
            try
            {
                MonoBehaviour c = Control();
                if (c != null && ((bool)_swimming.GetValue(c) || (bool)_waterBlock.GetValue(c) || c.IsInvoking("disableSwimming")))
                {
                    c.CancelInvoke("disableSwimming");
                    _armedAt = Time.realtimeSinceStartup;   // the prefix acts however long the restore took
                    _disable.Invoke(c, null);               // through the prefix: still armed
                    ended = " (at its end)";
                }
            }
            catch (Exception ex) { ended = " - ending it failed (" + (ex.InnerException ?? ex).Message + ")"; }
            int n = _quieted;
            _armed = false;
            _quieted = 0;
            if (n == 0) return "swim: ended during the restore without its exit";
            return "swim ended without its re-equip" + ended;
        }

        // Never throws into the game; the original always runs.
        private static void DisablePrefix(object __instance, out int __state)
        {
            __state = -1;
            try
            {
                if (!_armed || Time.realtimeSinceStartup - _armedAt > ArmedFor) return;
                __state = (bool)_onRope.GetValue(__instance) ? 1 : 0;
                _onRope.SetValue(__instance, true);
                _quieted++;
            }
            catch (Exception) { }
        }

        // A finalizer, so `onRope` is put back even if the original throws.
        private static void DisableFinalizer(object __instance, int __state)
        {
            if (__state < 0) return;
            try { _onRope.SetValue(__instance, __state == 1); }
            catch (Exception) { }
        }

        /// For the bridge: the swim fields as they stand.
        public static string Describe()
        {
            if (!Resolve()) return "swim: game members not found";
            MonoBehaviour c = Control();
            if (c == null) return "swim: no player animator";
            return "swimming " + _swimming.GetValue(c) + ", waterBlock " + _waterBlock.GetValue(c) +
                   ", exit pending " + c.IsInvoking("disableSwimming") + ", onRope " + _onRope.GetValue(c) +
                   ", armed " + _armed + ", quieted " + _quieted;
        }
    }
}
