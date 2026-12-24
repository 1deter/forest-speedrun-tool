using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The watcher's own live animals are not drawn during a replay of a
    // run that recorded its animals (T-2331; the author, 2026-12-24:
    // hiding what would interfere with the replay "makes complete sense").
    // PC 2026-12-24 (I-1206): live birds stayed drawn in a replay, 869 of
    // 869 readings, and one hung in front of the paused camera.
    //
    // HIDE ONLY, and nothing of theirs is changed for longer than a
    // camera's draw: each renderer of theirs that is on is switched off
    // as a camera begins to cull (Camera.onPreCull) and on again when that
    // same camera has drawn (Camera.onPostRender). Cameras it draws inside
    // itself meanwhile (the game's shadow cameras render from the main
    // camera's own pre-cull) find them off and do not put them back. Between frames every
    // renderer is as the game left it, so the game's own switching (a
    // goose's near and far model, a bird parked at 0,0,0) goes on
    // untouched and there is no state to put back at ESC, RESTART, a
    // Quick load or the title: Back() only stops the hooks. They still
    // move, sound and collide: not covered.
    //
    // Which animals: Game/ActorReader.LiveAnimals (the creatures pool's
    // animals, fish and sharks; the birds; the geese), asked twice a
    // second. A replay's own copies are in none of those lists.
    // Only ever called from WATCH.
    // ------------------------------------------------------------------
    public static class ReplayAnimals
    {
        private const float SweepEvery = 0.5f;

        private sealed class One
        {
            public GameObject Root;
            public Renderer[] Parts;   // every renderer under it, read once (inactive children too)
        }

        private static readonly List<One> _held = new List<One>();
        private static readonly List<GameObject> _live = new List<GameObject>();
        private static readonly List<Renderer> _off = new List<Renderer>();   // switched off for the camera drawing now
        private static bool _on;
        private static float _nextSweep;

        /// Animals hidden now (for the log and the tests of the PC).
        public static int Count { get { return _held.Count; } }

        /// From the replay's start. Returns what happened, for the log.
        public static string Hide()
        {
            if (_on) return "already hidden";
            // With recording switched off there is no reader yet: one of its own, for its lists only.
            if (ActorReader.Last == null) new ActorReader(null);
            _on = true;
            Camera.onPreCull += BeforeCull;
            Camera.onPostRender += AfterDraw;
            Sweep();
            return _held.Count + " not drawn during the replay";
        }

        /// Every frame of the replay: the list follows what the game has out.
        public static void Hold()
        {
            if (!_on) return;
            PutBack();   // nothing should be left over from a camera; if a draw never ended, it is undone here
            if (Time.unscaledTime < _nextSweep) return;
            Sweep();
        }

        /// The replay is over (its end, a restore under it, the title): drawn again from the
        /// next camera on. The number that were hidden, -1 when nothing was held.
        public static int Back()
        {
            if (!_on) return -1;
            _on = false;
            Camera.onPreCull -= BeforeCull;
            Camera.onPostRender -= AfterDraw;
            PutBack();
            int n = _held.Count;
            _held.Clear();
            _live.Clear();
            return n;
        }

        private static void Sweep()
        {
            _nextSweep = Time.unscaledTime + SweepEvery;
            _live.Clear();
            try { ActorReader.Last.LiveAnimals(_live); }
            catch (Exception) { return; }   // the list stays as it was
            for (int i = 0; i < _live.Count; i++)
            {
                GameObject go = _live[i];
                One had = null;
                for (int k = 0; k < _held.Count && had == null; k++) if (ReferenceEquals(_held[k].Root, go)) had = _held[k];
                if (had == null)
                {
                    had = new One();
                    had.Root = go;
                    had.Parts = go.GetComponentsInChildren<Renderer>(true);
                    _held.Add(had);
                }
            }
            // One the game parked or pooled stays known (a bird switched on again is hidden from
            // its first frame, not at the next look); only a destroyed one goes.
            for (int i = _held.Count - 1; i >= 0; i--) if (_held[i].Root == null) _held.RemoveAt(i);
            _live.Clear();
        }

        private static Camera _by;   // the camera they are off for

        private static void BeforeCull(Camera cam)
        {
            if (!_on) return;
            // A camera drawn inside another's draw: they are off already, and stay off until the outer one ends.
            if (_off.Count > 0 && _by != null && !ReferenceEquals(_by, cam)) return;
            _by = cam;
            try
            {
                for (int i = 0; i < _held.Count; i++)
                {
                    One a = _held[i];
                    if (a.Root == null || !a.Root.activeInHierarchy) continue;
                    for (int k = 0; k < a.Parts.Length; k++)
                    {
                        Renderer r = a.Parts[k];
                        if (r == null || !r.enabled) continue;
                        r.enabled = false;
                        _off.Add(r);
                    }
                }
            }
            catch (Exception) { }
        }

        private static void AfterDraw(Camera cam)
        {
            if (ReferenceEquals(_by, cam)) PutBack();
        }

        private static void PutBack()
        {
            for (int i = 0; i < _off.Count; i++)
            {
                try { if (_off[i] != null) _off[i].enabled = true; }
                catch (Exception) { }
            }
            _off.Clear();
            _by = null;
        }
    }
}
