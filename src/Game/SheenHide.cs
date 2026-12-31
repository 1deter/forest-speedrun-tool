using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's round pictures at a thing a replay hides (a leaf at a
    // flower, the padlock at a shut suitcase; SheenBillboard). The game
    // switches their renderers by the distance in every frame (IL), so a
    // renderer off does not last: they lose their mesh until it is shown
    // again (T-2261, T-2849).
    // ------------------------------------------------------------------
    internal sealed class SheenHide
    {
        private readonly List<MeshFilter> _pictures = new List<MeshFilter>();   // on or off now
        private readonly List<Mesh> _were = new List<Mesh>();                   // the mesh taken off each; null = it had none yet

        private static Type _board;
        private static bool _looked;

        private static bool Known()
        {
            if (!_looked)
            {
                _looked = true;
                _board = GameBridge.FindGameType("SheenBillboard");
            }
            return _board != null;
        }

        /// It draws such a picture.
        public static bool Is(Renderer r) { return Known() && r.GetComponent(_board) != null; }

        /// All at or below `root`, until Show.
        public void Hide(GameObject root)
        {
            if (!Known()) return;
            Component[] boards = root.GetComponentsInChildren(_board, true);
            for (int i = 0; i < boards.Length; i++)
            {
                MeshFilter f = boards[i].GetComponent<MeshFilter>();
                if (f == null) continue;
                _pictures.Add(f);
                _were.Add(null);
            }
            Again();
        }

        /// At each look: one that was never on gets its mesh as it first comes on.
        public void Again()
        {
            for (int i = 0; i < _pictures.Count; i++)
            {
                Mesh m = _pictures[i] != null ? _pictures[i].sharedMesh : null;
                if (m == null) continue;
                _were[i] = m;
                _pictures[i].sharedMesh = null;
            }
        }

        public void Show()
        {
            for (int i = 0; i < _pictures.Count; i++) if (_pictures[i] != null && _were[i] != null && _pictures[i].sharedMesh == null) _pictures[i].sharedMesh = _were[i];
            _pictures.Clear();
            _were.Clear();
        }
    }
}
