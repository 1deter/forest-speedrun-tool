using System;
using System.Reflection;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The camera that draws the game's key prompts (HudGui.ActionIconCams),
    // for the run file's recorder and the replay alike (T-1192).
    // ------------------------------------------------------------------
    public static class GameHud
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static FieldInfo _cams;
        private static MethodInfo _check;

        public static Camera PromptCamera()
        {
            object hud = Hud();
            if (hud == null) return null;
            if (_cams == null) _cams = hud.GetType().GetField("ActionIconCams", Inst);
            return _cams != null ? _cams.GetValue(hud) as Camera : null;
        }

        /// The game sets its HUD's cameras for the view that is shown now
        /// (HudGui.CheckHudState). False when it could not.
        public static bool Check()
        {
            try
            {
                object hud = Hud();
                if (hud == null) return false;
                if (_check == null) _check = hud.GetType().GetMethod("CheckHudState", Inst, null, Type.EmptyTypes, null);
                if (_check == null) return false;
                _check.Invoke(hud, null);
                return true;
            }
            catch (Exception) { return false; }
        }

        private static object Hud()
        {
            object hud = GameBridge.ReadStaticField("TheForest.Utils.Scene", "HudGui");
            return hud as UnityEngine.Object != null ? hud : null;
        }
    }
}
