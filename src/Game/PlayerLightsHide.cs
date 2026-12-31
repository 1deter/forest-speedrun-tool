using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The watcher's own lights out of a replay (tester, 2026-12-22: his
    // lighter lit the runner's dark cave, a bomb in his hand blinked through
    // the whole run). Game/PlayerBodyHide hides what he holds; its lights
    // shone on. The ghost has its own copies, lit as the run was.
    //
    // Each is off only while a frame is drawn: from LateUpdate (after the
    // scripts and coroutines that blink or relight them) to the end of the
    // frame. So the game never sees them off, and whenever the replay ends
    // they are as the game has them, not as they were when it began.
    //
    // A BURNING WEAPON'S FLAME LEAVES THE HAND (IL, game-notes *Lights and fire
    // in the hand*: it unparents itself and follows the weapon), its light with
    // it: neither this nor PlayerBodyHide found them under the body (I-1718).
    // The weapon's own script keeps hold of the light, and the flame is what
    // the light hangs on (inferred from the pictures, not read).
    // ------------------------------------------------------------------
    internal sealed class PlayerLightsHide : MonoBehaviour
    {
        private readonly List<Light> _found = new List<Light>();
        private readonly List<Light> _off = new List<Light>();
        private readonly WaitForEndOfFrame _drawn = new WaitForEndOfFrame();
        private readonly List<Renderer> _flames = new List<Renderer>();
        private readonly List<Renderer> _flamesOff = new List<Renderer>();
        private readonly List<HeldFx.Burner> _burners = new List<HeldFx.Burner>();
        private Animator _burnersOf;
        private Transform _keep;
        private int _asked = -1;

        /// This frame is drawn without them. `keep`: the flown camera; what hangs
        /// on it is left, as PlayerBodyHide does. From Update, every frame.
        internal void Hide(Transform keep)
        {
            _keep = keep;
            if (_asked < Time.frameCount - 1) _burnersOf = null;   // a replay begins: its load may have made other weapons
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
                for (int i = 0; i < _found.Count; i++) Off(_found[i]);
                if (_burnersOf != body)
                {
                    HeldFx.BurnersOf(body.gameObject, _burners);
                    _burnersOf = body;
                }
                for (int i = 0; i < _burners.Count; i++) LooseOff(_burners[i].Light, body.transform);
            }
            catch (Exception ex) { Lifecycle.Fail("PlayerLightsHide.LateUpdate", ex); Back(); }
        }

        private void Off(Light l)
        {
            if (!l.enabled || (_keep != null && l.transform.IsChildOf(_keep))) return;
            l.enabled = false;
            _off.Add(l);
        }

        // A fire's light that hangs on the body no more, and the flame it left with.
        private void LooseOff(Light fire, Transform body)
        {
            if (fire == null || fire.transform.IsChildOf(body)) return;
            if (fire.gameObject.activeInHierarchy) Off(fire);
            Component flame = HeldFx.LooseFlame != null ? fire.GetComponentInParent(HeldFx.LooseFlame) : null;
            if (flame == null) return;
            flame.GetComponentsInChildren<Renderer>(false, _flames);
            for (int i = 0; i < _flames.Count; i++)
            {
                if (!_flames[i].enabled) continue;
                _flames[i].enabled = false;
                _flamesOff.Add(_flames[i]);
            }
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
            for (int i = 0; i < _flamesOff.Count; i++) if (_flamesOff[i] != null) _flamesOff[i].enabled = true;
            _flamesOff.Clear();
        }
    }
}
