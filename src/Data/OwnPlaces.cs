using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// Things of which the game moves one along with the player and never puts it back (T-2649): where each belongs, and
    /// which one is to go back now. Pure (tested).
    public sealed class OwnPlaces<T> where T : class
    {
        private readonly Dictionary<T, Vector3> _own = new Dictionary<T, Vector3>();
        private T _moved;

        /// Noted before anything moves it: the first place seen is its own.
        public void Note(T one, Vector3 place) { if (!_own.ContainsKey(one)) _own[one] = place; }

        public bool Own(T one, out Vector3 place) { return _own.TryGetValue(one, out place); }

        /// Each frame, `here` being the one the game moves now, null for none: the one it has just left, else null.
        public T Left(T here)
        {
            T left = ReferenceEquals(_moved, here) ? null : _moved;
            _moved = here;
            return left;
        }

        public void Clear() { _own.Clear(); _moved = null; }
    }
}
