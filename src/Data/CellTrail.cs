using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Where a replay's camera was, for the time after it (T-2010): the game
    // asks trees, bushes and plants for their look only round the player, so
    // what the replay woke far off would stay up. Each place is asked once
    // more, a share of the frames each, never the whole map at once: that
    // was one long frame, and touched things no replay had come near.
    // Looks come and go on the game's time: a frame in which it stands (the
    // pause menu, the wait for the first move) counts for nothing.
    // ------------------------------------------------------------------
    public sealed class CellTrail
    {
        public const float Apart = 150f;     // metres: the middle cells asked round one place reach 125 to 375
        public const float ByBody = 125f;    // the game asks there by itself
        public const float First = 3.5f;     // seconds for the watcher's own place alone, and past FarViews' second look: no zone of plants is woken again
        public const int Share = 2;          // every other frame is the trail's
        public const int Turns = 100;        // asked that often, a place is through (2 s of frames were enough, PC 2026-12-24)

        private readonly List<Vector3> _spots = new List<Vector3>();
        private float _from, _last;
        private int _frame, _turn;

        public int Count { get { return _spots.Count; } }

        /// The camera is here.
        public void Pass(Vector3 p)
        {
            for (int i = _spots.Count - 1; i >= 0; i--) if (Flat(_spots[i] - p) < Apart * Apart) return;
            _spots.Add(p);
        }

        /// The replay is over.
        public void Begin(float now)
        {
            _from = now + First;
            _last = now;
            _turn = 0;
        }

        /// The place to ask in this frame; false = the watcher's own.
        public bool Next(float now, Vector3 body, out Vector3 spot)
        {
            spot = Vector3.zero;
            if (now <= _last) return false;
            _last = now;
            while (_spots.Count > 0 && _turn == 0 && Flat(_spots[_spots.Count - 1] - body) < ByBody * ByBody) _spots.RemoveAt(_spots.Count - 1);
            if (_spots.Count == 0 || now < _from || ++_frame % Share != 0) return false;
            spot = _spots[_spots.Count - 1];   // the last first: the replay ended there
            if (++_turn < Turns) return true;
            _turn = 0;
            _spots.RemoveAt(_spots.Count - 1);
            return true;
        }

        public void Clear()
        {
            _spots.Clear();
            _turn = 0;
        }

        private static float Flat(Vector3 v) { return v.x * v.x + v.z * v.z; }
    }
}
