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
    // A BURNING WEAPON'S FLAME LEAVES THE HAND (game-notes *Lights and fire in
    // the hand*: it unparents itself and follows the weapon) with a light of its
    // own: neither this nor PlayerBodyHide finds them under the body (I-1718).
    // Nothing on the body leads there either, only the flame's script knows
    // whose it is (read live 2026-12-31). So the scene is asked for the flames,
    // and only when a weapon has a fire that was not there before: that search
    // is too long for every frame.
    //
    // THE GAME'S MARK FOR WHERE A THROW LANDS (a bomb in the hand: a pale shaft
    // and a ring) hangs on the HUD and is aimed with the camera, so it flew
    // along with the replay's (I-1719). It goes the same way.
    // ------------------------------------------------------------------
    internal sealed class PlayerLightsHide : MonoBehaviour
    {
        private readonly List<Light> _found = new List<Light>();
        private readonly List<Light> _off = new List<Light>();
        private readonly WaitForEndOfFrame _drawn = new WaitForEndOfFrame();
        private readonly List<Renderer> _flames = new List<Renderer>();
        private readonly List<Renderer> _flamesOff = new List<Renderer>();
        private readonly List<HeldFx.Burner> _burners = new List<HeldFx.Burner>();
        private readonly List<Light> _fires = new List<Light>();            // each burner's, as last seen
        private readonly List<Component> _loose = new List<Component>();    // the flames out of his hand
        private readonly List<Transform> _marks = new List<Transform>();
        private const int Looks = 3;
        private const float LookEvery = 0.5f;
        private int _looks;
        private float _lookNext;
        private Animator _burnersOf;
        private Transform _keep;
        private int _asked = -1;

        /// This frame is drawn without them. `keep`: the flown camera; what hangs
        /// on it is left, as PlayerBodyHide does. From Update, every frame.
        internal void Hide(Transform keep)
        {
            _keep = keep;
            if (_asked < Time.frameCount - 1)
            {
                // A replay begins: its load may have made other weapons, and another HUD.
                _burnersOf = null;
                HeldFx.ThrowMarks(_marks);
            }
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
                    _fires.Clear();
                    for (int i = 0; i < _burners.Count; i++) _fires.Add(null);
                    _loose.Clear();
                    _looks = 0;
                }
                Loose(body.transform);
                for (int i = 0; i < _marks.Count; i++) if (_marks[i] != null) RenderersOff(_marks[i], true);
            }
            catch (Exception ex) { Lifecycle.Fail("PlayerLightsHide.LateUpdate", ex); Back(); }
        }

        private void Off(Light l)
        {
            if (!l.enabled || (_keep != null && l.transform.IsChildOf(_keep))) return;
            l.enabled = false;
            _off.Add(l);
        }

        // The flames that left his hand, and their lights.
        private void Loose(Transform body)
        {
            for (int i = 0; i < _burners.Count; i++)
            {
                Light fire = _burners[i].Light;
                if (fire == null || ReferenceEquals(fire, _fires[i])) continue;
                _fires[i] = fire;
                _looks = Looks;   // it may leave the hand a frame later
                _lookNext = 0f;
            }
            if (_looks > 0 && Time.realtimeSinceStartup >= _lookNext)
            {
                _looks--;
                _lookNext = Time.realtimeSinceStartup + LookEvery;
                HeldFx.LooseFlamesOf(body, _loose);
                if (_loose.Count > 0) _looks = 0;
            }
            for (int i = 0; i < _loose.Count; i++)
            {
                if (_loose[i] == null) continue;   // burnt out
                _loose[i].GetComponentsInChildren<Light>(false, _found);
                for (int k = 0; k < _found.Count; k++) Off(_found[k]);
                RenderersOff(_loose[i].transform, false);
            }
        }

        private void RenderersOff(Transform of, bool inactive)
        {
            of.GetComponentsInChildren<Renderer>(inactive, _flames);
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
