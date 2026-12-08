using System;
using System.Reflection;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Which ride / climb mode the player is in (cliff climb, sled, hang
    // glider, zipline): the read the run file needs (WorldEvents, the
    // audit). Ending and putting one back is the practice file's
    // Game/RideTools, where the game's names are explained (T-0474).
    // ------------------------------------------------------------------
    public static class RideModes
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private static bool _resolved;
        private static FieldInfo _animControl, _specialActions;
        private static FieldInfo _cliff, _sled, _glider, _onZip;
        private static Type _zipAction;

        private static void Resolve()
        {
            if (_resolved) return;
            _resolved = true;
            Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            Type anim = GameBridge.FindGameType("playerAnimatorControl");
            _zipAction = GameBridge.FindGameType("playerZipLineAction");
            if (local != null)
            {
                _animControl = local.GetField("AnimControl", Any);
                _specialActions = local.GetField("SpecialActions", Any);
            }
            if (anim != null)
            {
                _cliff = anim.GetField("cliffClimb", Any);
                _sled = anim.GetField("doSledPushMode", Any);
                _glider = anim.GetField("flyingGlider", Any);
            }
            if (_zipAction != null) _onZip = _zipAction.GetField("_onZipLine", Any);
        }

        private static object Anim()
        {
            object a = _animControl != null ? _animControl.GetValue(null) : null;
            return (a as UnityEngine.Object) != null ? a : null;
        }

        private static Component Action(Type t)
        {
            if (t == null || _specialActions == null) return null;
            GameObject go = _specialActions.GetValue(null) as GameObject;
            if (go == null) return null;
            Component[] found = go.GetComponentsInChildren(t, true);
            return found != null && found.Length > 0 ? found[0] : null;
        }

        private static bool Flag(FieldInfo f, object o)
        {
            try { return f != null && o != null && (bool)f.GetValue(o); }
            catch (Exception) { return false; }
        }

        /// The mode the player is in now: "cliff climb", "sled", "glider",
        /// "zipline", or "".
        public static string Current()
        {
            try
            {
                Resolve();
                object anim = Anim();
                if (Flag(_cliff, anim)) return "cliff climb";
                if (Flag(_sled, anim)) return "sled";
                if (Flag(_glider, anim)) return "glider";
                if (Flag(_onZip, Action(_zipAction))) return "zipline";
            }
            catch (Exception) { }
            return "";
        }
    }
}
