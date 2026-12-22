using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The watcher's own lights out of a replay (author's QA, 2026-12-22: his
    // lighter lit the runner's dark cave, a bomb in his hand blinked through
    // the whole run). Game/PlayerBodyHide hides what he holds; its lights
    // shone on. The ghost has its own copies, lit as the run was.
    //
    // Each is off only while a frame is drawn: from LateUpdate (after the
    // scripts and coroutines that blink or relight them) to the end of the
    // frame. So the game never sees them off, and whenever the replay ends
    // they are as the game has them, not as they were when it began.
    // ------------------------------------------------------------------
    internal sealed class PlayerLightsHide : MonoBehaviour
    {
        private readonly List<Light> _found = new List<Light>();
        private readonly List<Light> _off = new List<Light>();
        private readonly WaitForEndOfFrame _drawn = new WaitForEndOfFrame();
        private Transform _keep;
        private int _asked = -1;

        /// This frame is drawn without them. `keep`: the flown camera; what hangs
        /// on it is left, as PlayerBodyHide does. From Update, every frame.
        internal void Hide(Transform keep)
        {
            _keep = keep;
            _asked = Time.frameCount;
        }

        /// On again now, not at the frame's end; none is off until the next Hide.
        internal void Show()
        {
            _asked = -1;
            Back();
        }

        private void OnEnable() { try { StartCoroutine(AfterDrawing()); } catch (Exception ex) { Lifecycle.Fail("PlayerLightsHide.OnEnable", ex); } }

        private void OnDisable() { try { Back(); } catch (Exception ex) { Lifecycle.Fail("PlayerLightsHide.OnDisable", ex); } }

        private void LateUpdate()
        {
            try
            {
                Back();
                if (_asked != Time.frameCount) return;
                Animator body = AnimReader.PlayerAnimator();
                if (body == null) return;
                body.GetComponentsInChildren<Light>(false, _found);   // those of an object that is off shine on nothing
                for (int i = 0; i < _found.Count; i++)
                {
                    Light l = _found[i];
                    if (!l.enabled || (_keep != null && l.transform.IsChildOf(_keep))) continue;
                    l.enabled = false;
                    _off.Add(l);
                }
            }
            catch (Exception ex) { Lifecycle.Fail("PlayerLightsHide.LateUpdate", ex); Back(); }
        }

        private System.Collections.IEnumerator AfterDrawing()
        {
            while (true)
            {
                yield return _drawn;
                Back();
            }
        }

        private void Back()
        {
            for (int i = 0; i < _off.Count; i++) if (_off[i] != null) _off[i].enabled = true;
            _off.Clear();
        }
    }
}
