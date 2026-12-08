using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The practice file's rope writes (T-0474 cut 4): capture, leave, put
    // back. What the game does and why is Game/RopeClimb's comment; the
    // reads (OnRope, IsOnRope, the rope action and root) are its, in the
    // run file.
    // ------------------------------------------------------------------
    public static class RopeTools
    {
        private static FieldInfo _animControl;    // static LocalPlayer.AnimControl
        private static MethodInfo _exit;          // playerAnimatorControl.exitClimbMode()
        private static MethodInfo _enterTop;      // PlayerClimbRopeAction.enterClimbRopeTop(Transform)
        private static MethodInfo _enterBottom;   // PlayerClimbRopeAction.enterClimbRope(Transform)
        private static FieldInfo _climbIdleHash, _climbHash, _doingClimb; // the action's tag hashes, doingClimb
        private static FieldInfo _lpTransform, _lpAnimator; // static LocalPlayer.Transform / Animator
        private static Type _climbTop;            // activateClimbTop
        private static Type _climbBottom;         // activateClimb
        private static bool _resolved;

        private static bool OnRope() { return RopeClimb.OnRope(); }
        private static bool IsOnRope() { return RopeClimb.IsOnRope(); }
        private static Component Action() { return RopeClimb.Action(); }

        /// The rope the player is on, as a scene path; "" when not climbing.
        public static string Capture()
        {
            try
            {
                if (!OnRope()) return "";
                Transform root = RopeClimb.RopeRoot();
                return root != null ? PathOf(root) : "";
            }
            catch (Exception) { return ""; }
        }

        /// Ends a climb in progress with the game's own exit. Says so; ""
        /// when the player was not on a rope.
        public static string Leave()
        {
            try
            {
                if (!OnRope() || !Resolve()) return "";
                _exit.Invoke(_animControl.GetValue(null), null);
                return "left the rope";
            }
            catch (Exception ex) { return "rope: leave failed (" + (ex.InnerException ?? ex).Message + ")"; }
        }

        /// Before a restore: the captured climb, or none. `at` = the
        /// captured spot. On the captured rope already = left alone;
        /// otherwise the current climb is ended and the captured rope
        /// entered from the bottom (HoldHeight puts the height back).
        public static string Prepare(string captured, Vector3 at)
        {
            try
            {
                if (captured.Length == 0) return Leave();
                if (!Resolve()) return "rope: game types not found";
                Transform root = Pick(captured, at);
                if (root == null) return "rope: '" + captured + "' not found";
                Component action = Action();
                if (action == null) return "rope: no climb action on the player";
                if (OnRope() && RopeClimb.RopeRoot() == root) return "";
                string left = Leave();
                Component bottom = _climbBottom != null ? root.GetComponentInChildren(_climbBottom, true) : null;
                if (bottom != null && _enterBottom != null)
                    _enterBottom.Invoke(action, new object[] { bottom.transform });
                else
                {
                    Component top = root.GetComponentInChildren(_climbTop, true);
                    if (top == null) return "rope: '" + captured + "' has no trigger";
                    _enterTop.Invoke(action, new object[] { top.transform });
                }
                return (left.Length > 0 ? left + ", " : "") + "back on the rope (" + root.name + ")";
            }
            catch (Exception ex) { return "rope: failed (" + (ex.InnerException ?? ex).Message + ")"; }
        }

        /// After the restore: once the climb idles (the grab's root motion
        /// done, at most 3 s), the player back at the captured spot. A rope
        /// the restore re-created (dismantled since the capture) is entered
        /// here. `done` gets the log text ("" when there was no rope).
        public static IEnumerator HoldHeight(string captured, Vector3 at, Action<string> done)
        {
            if (string.IsNullOrEmpty(captured) || !Resolve()) { if (done != null) done(""); yield break; }
            string note = IsOnRope() ? "" : Prepare(captured, at);
            float until = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < until && IsOnRope() && !Idle()) yield return null;
            string result;
            try
            {
                Transform player = _lpTransform != null ? _lpTransform.GetValue(null) as Transform : null;
                if (!IsOnRope() || player == null) result = "rope: not on the rope after the restore";
                else
                {
                    player.position = at;
                    result = "on the rope at y " + at.y.ToString("F1") + (Idle() ? "" : " (still grabbing after 3 s)");
                }
            }
            catch (Exception ex) { result = "rope: putting the height back failed (" + (ex.InnerException ?? ex).Message + ")"; }
            if (done != null) done(note.Length > 0 ? note + ", " + result : result);
        }

        // The climb's own idle / climbing state (stickToRope's test), with
        // doingClimb set (0-2.6 s after the entry).
        private static bool Idle()
        {
            Animator animator = _lpAnimator != null ? _lpAnimator.GetValue(null) as Animator : null;
            Component action = Action();
            if (animator == null || action == null || _climbIdleHash == null || _climbHash == null) return true;
            if (animator.IsInTransition(0)) return false;
            int tag = animator.GetCurrentAnimatorStateInfo(0).tagHash;
            bool climbing = tag == (int)_climbIdleHash.GetValue(action) || tag == (int)_climbHash.GetValue(action);
            return climbing && (_doingClimb == null || (bool)_doingClimb.GetValue(action));
        }

        /// The rope root at `captured` nearest `at` (built ropes share one
        /// path); null when none.
        private static Transform Pick(string captured, Vector3 at)
        {
            UnityEngine.Object[] tops = UnityEngine.Object.FindObjectsOfType(_climbTop);
            Transform best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < tops.Length; i++)
            {
                Component c = tops[i] as Component;
                Transform root = c != null ? c.transform.parent : null;
                if (root == null || PathOf(root) != captured) continue;
                Vector3 d = c.transform.position - at;
                d.y = 0f;
                if (d.sqrMagnitude < bestD) { bestD = d.sqrMagnitude; best = root; }
            }
            if (best != null) return best;
            GameObject found = GameObject.Find(captured);
            return found != null ? found.transform : null;
        }

        private static FieldInfo IntField(FieldInfo f, Type type)
        {
            return f != null && f.FieldType == type ? f : null;
        }

        private static string PathOf(Transform t)
        {
            string s = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) s = p.name + "/" + s;
            return s;
        }

        private static bool Resolve()
        {
            if (_resolved) return _enterTop != null;
            _resolved = true;
            const BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            Type anim = GameBridge.FindGameType("playerAnimatorControl");
            Type ropeAction = GameBridge.FindGameType("TheForest.Player.Actions.PlayerClimbRopeAction");
            _climbTop = GameBridge.FindGameType("activateClimbTop");
            _climbBottom = GameBridge.FindGameType("activateClimb");
            if (local == null || anim == null || ropeAction == null || _climbTop == null) return false;
            _animControl = local.GetField("AnimControl", stat);
            _exit = anim.GetMethod("exitClimbMode", inst, null, Type.EmptyTypes, null);
            if (_animControl == null || _exit == null) return false;
            _enterTop = ropeAction.GetMethod("enterClimbRopeTop", inst, null, new[] { typeof(Transform) }, null);
            _enterBottom = ropeAction.GetMethod("enterClimbRope", inst, null, new[] { typeof(Transform) }, null);
            _climbIdleHash = IntField(ropeAction.GetField("_climbIdleHash", inst), typeof(int));
            _climbHash = IntField(ropeAction.GetField("_climbHash", inst), typeof(int));
            _doingClimb = IntField(ropeAction.GetField("doingClimb", inst), typeof(bool));
            _lpTransform = local.GetField("Transform", stat);
            _lpAnimator = local.GetField("Animator", stat);
            return _enterTop != null;
        }
    }
}
