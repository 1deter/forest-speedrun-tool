using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's black boxes around the caves (T-1068; bridge + IL,
    // 2026-12-22, tasks/notes/pc-2026-12-22f): light-blocking meshes with
    // no collider, in two groups -
    //   Cave_Blockers/*             (scene CaveProps_Streaming) one per cave
    //   Sections/EndGame_Blocking/* (scene endgame_streaming) around the lab
    // From a freecam or noclip outside the cave walls they fill the view.
    //
    // Hidden by shadowCastingMode = ShadowsOnly, not enabled = false: the
    // mesh still casts its shadow (the reason it is there), and Cave 5's
    // CaveBlockingMask.Update sets its renderer's enabled every frame, which
    // would undo the other way. Each mesh's own mode is put back (they are
    // not all TwoSided).
    //
    // Both scenes stream: a group is looked for again while it is missing,
    // at most once per Sync, and a destroyed mesh drops out of the list.
    // ------------------------------------------------------------------
    public static class CaveBlockers
    {
        private static readonly string[] Groups = { "Cave_Blockers", "Sections/EndGame_Blocking" };

        private static readonly GameObject[] _roots = new GameObject[Groups.Length];
        private static readonly int[] _children = new int[Groups.Length];
        private static readonly List<MeshRenderer> _held = new List<MeshRenderer>();
        private static readonly List<ShadowCastingMode> _modes = new List<ShadowCastingMode>();

        /// Meshes switched to shadows only right now.
        public static int Hidden { get { return _held.Count; } }

        /// Hides the groups that are loaded and not held yet. Cheap when nothing
        /// changed (two null checks and two child counts); call it on a throttle.
        /// Returns how many meshes it took in this call.
        public static int Hide(ManualLogSource log)
        {
            int took = 0;
            try
            {
                Prune();
                for (int g = 0; g < Groups.Length; g++)
                {
                    GameObject root = _roots[g];
                    if (root == null)
                    {
                        root = GameObject.Find(Groups[g]);
                        _roots[g] = root;
                        _children[g] = -1;
                        if (root == null) continue;
                    }
                    int n = root.transform.childCount;
                    if (n == _children[g]) continue;
                    _children[g] = n;
                    MeshRenderer[] rs = root.GetComponentsInChildren<MeshRenderer>(true);
                    for (int i = 0; i < rs.Length; i++)
                    {
                        MeshRenderer r = rs[i];
                        if (r == null || _held.Contains(r)) continue;
                        _held.Add(r);
                        _modes.Add(r.shadowCastingMode);
                        r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                        took++;
                    }
                }
            }
            catch (Exception ex)
            {
                if (log != null) log.LogWarning("Black boxes: could not hide them (" + ex.GetType().Name + ": " + ex.Message + ").");
            }
            return took;
        }

        /// Puts every held mesh's own shadow mode back. Returns how many.
        public static int Show()
        {
            int n = 0;
            for (int i = 0; i < _held.Count; i++)
            {
                MeshRenderer r = _held[i];
                if (r == null) continue;
                try { r.shadowCastingMode = _modes[i]; n++; } catch (Exception) { }
            }
            _held.Clear();
            _modes.Clear();
            for (int g = 0; g < Groups.Length; g++) { _roots[g] = null; _children[g] = -1; }
            return n;
        }

        // Meshes whose scene was unloaded.
        private static void Prune()
        {
            for (int i = _held.Count - 1; i >= 0; i--)
            {
                if (_held[i] != null) continue;
                _held.RemoveAt(i);
                _modes.RemoveAt(i);
            }
        }
    }
}
