using System;
using System.Reflection;
using ForestOverlay.Data;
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
        private static FieldInfo _cams, _book;
        private static MethodInfo _check;

        public static Camera PromptCamera()
        {
            object hud = Hud();
            if (hud == null) return null;
            if (_cams == null) _cams = hud.GetType().GetField("ActionIconCams", Inst);
            return _cams != null ? _cams.GetValue(hud) as Camera : null;
        }

        /// The camera that draws the keys and the cursor over the open book (HudGui.BookCam; live 2026-12-30).
        public static Camera BookCamera()
        {
            object hud = Hud();
            if (hud == null) return null;
            if (_book == null) _book = hud.GetType().GetField("BookCam", Inst);
            return _book != null ? _book.GetValue(hud) as Camera : null;
        }

        /// Puts a replay's copy of interface pieces where it stands, each kind (n) before a camera of its
        /// own: near 0, for thousands of metres down, as they were, a camera's own sums were 4 to 8 pixels
        /// off (PC, 2026-12-22). The game's interface stands at z 400 and on and is looked at along z;
        /// these are turned about, so that neither is ever before the other's cameras.
        public static void StandCopy(Transform root, int n)
        {
            root.position = new Vector3(100f * n, 0f, 0f);   // n may be below 0: the other side
            root.rotation = Quaternion.Euler(0f, 180f, 0f);
        }

        /// The place, in the camera's own frame, that it shows `x` and `y` screen heights from the middle, `z` far.
        public static Vector3 Before(Camera camera, float x, float y, float z)
        {
            float height = camera.orthographic ? 2f * camera.orthographicSize : 2f * z * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            return new Vector3(x * height, y * height, z);
        }

        /// Where the game's UiFollowTarget puts a place in the world, for Before: screen heights from
        /// the middle, no nearer and no farther than its limits. False behind the eyes.
        public static bool OnScreen(Camera view, Vector3 place, PromptTrack follow, out Vector3 at)
        {
            Vector3 p = view.WorldToViewportPoint(place - view.transform.up * follow.Drop);
            bool ahead = p.z > 0f;
            p += follow.Screen;
            at = new Vector3((p.x - 0.5f) * view.aspect, p.y - 0.5f, follow.Distance(p.z, Screen.height));
            return ahead;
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
