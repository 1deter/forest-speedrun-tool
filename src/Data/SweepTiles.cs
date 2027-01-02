using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The ground round the runner in columns, to be searched one at a
    // reading: the search that asked for all of it at once took up to
    // 0.99 ms of a frame of the run (T-2891). The nearest first, so that what is beside the
    // runner is met as soon as before; a column with more in it than one
    // answer holds is asked again in quarters.
    // ------------------------------------------------------------------
    public sealed class SweepTiles
    {
        public const int Side = 5;                // columns in a row, so 25 in all
        public const float Smallest = 2.5f;       // half a column; one as small as this is not cut up again

        private struct Tile { public float X, Z, Half; }

        private readonly Tile[] _order = new Tile[Side * Side];      // round 0, the nearest last
        private readonly List<Tile> _left = new List<Tile>(Side * Side + 16);
        private Vector3 _from;
        private Tile _now;

        /// `reach`: how far out the columns go, to each side.
        public SweepTiles(float reach)
        {
            float half = reach / Side;
            for (int i = 0; i < _order.Length; i++)
            {
                Tile t;
                t.Half = half;
                t.X = (i % Side - (Side - 1) * 0.5f) * 2f * half;
                t.Z = (i / Side - (Side - 1) * 0.5f) * 2f * half;
                int at = i;
                for (; at > 0 && Far(_order[at - 1]) < Far(t); at--) _order[at] = _order[at - 1];
                _order[at] = t;
            }
        }

        private static float Far(Tile t) { return t.X * t.X + t.Z * t.Z; }

        public int Left { get { return _left.Count; } }

        public void Begin(Vector3 from)
        {
            _from = from;
            _left.Clear();
            for (int i = 0; i < _order.Length; i++) _left.Add(_order[i]);
        }

        public void Clear() { _left.Clear(); }

        /// The next column's middle and half its width; false when all were asked.
        public bool Next(out Vector3 middle, out float half)
        {
            middle = _from;
            half = 0f;
            if (_left.Count == 0) return false;
            _now = _left[_left.Count - 1];
            _left.RemoveAt(_left.Count - 1);
            middle = new Vector3(_from.x + _now.X, _from.y, _from.z + _now.Z);
            half = _now.Half;
            return true;
        }

        /// The one just given held more than an answer: its quarters come next. False: it is as small as they get.
        public bool Split()
        {
            if (_now.Half <= Smallest) return false;
            Tile t;
            t.Half = _now.Half * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                t.X = _now.X + (i % 2 == 0 ? -t.Half : t.Half);
                t.Z = _now.Z + (i / 2 == 0 ? -t.Half : t.Half);
                _left.Add(t);
            }
            return true;
        }
    }
}
