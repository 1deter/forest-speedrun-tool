using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The live player's body hidden while the replay camera is on (T-0975):
    // a restore leaves the runner at the spot's start, inside the ghost.
    // Renderers only, under player_BASE (LocalPlayer.Animator's object,
    // game-notes *A copy of the player's body*): no object is deactivated,
    // so the camera, the listener and streaming carry on. What hangs under
    // the flown camera (it lives in player_BASE) is left drawn.
    // ------------------------------------------------------------------
    public static class PlayerBodyHide
    {
        private static readonly List<Renderer> _off = new List<Renderer>();
        private static readonly List<Renderer> _found = new List<Renderer>();

        /// Call every frame while hidden: a model the game shows meanwhile
        /// (a late re-equip) goes too. `keep`: the flown camera. Returns how
        /// many this call hid.
        public static int Hide(Transform keep)
        {
            Animator body = AnimReader.PlayerAnimator();
            if (body == null) return 0;
            body.GetComponentsInChildren<Renderer>(true, _found);
            int n = 0;
            for (int i = 0; i < _found.Count; i++)
            {
                Renderer r = _found[i];
                if (r == null || !r.enabled || (keep != null && r.transform.IsChildOf(keep))) continue;
                r.enabled = false;
                if (!_off.Contains(r)) _off.Add(r);
                n++;
            }
            return n;
        }

        /// Everything Hide switched off is on again, this frame.
        public static void Show()
        {
            for (int i = 0; i < _off.Count; i++)
                if (_off[i] != null) _off[i].enabled = true;
            _off.Clear();
        }

        /// A copy taken off the live player while it is hidden (the replay's
        /// arms) must not take the hiding with it. Both hierarchies are the
        /// same shape.
        public static void ShowOnCopy(GameObject src, GameObject copy)
        {
            if (_off.Count == 0) return;
            Renderer[] a = src.GetComponentsInChildren<Renderer>(true);
            Renderer[] b = copy.GetComponentsInChildren<Renderer>(true);
            if (a.Length != b.Length) return;
            for (int i = 0; i < a.Length; i++)
                if (b[i] != null && _off.Contains(a[i])) b[i].enabled = true;
        }
    }
}
