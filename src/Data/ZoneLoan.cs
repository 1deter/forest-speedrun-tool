using System;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // What a save holds of the world's zones of small plants (their seed
    // and one byte a plant), kept while a replay has the game look from
    // the runner's place and given back after it (T-1226; the game side is
    // Game/FarViews). A zone that shows when the replay begins has not
    // written yet what was taken from it: the game does that as it hides
    // it, so such a zone is read then.
    // ------------------------------------------------------------------
    public sealed class ZoneLoan
    {
        private sealed class Zone
        {
            public int Seed;
            public byte[] States;
            public object Plants;   // the zone's own list of them, for the caller
            public bool Unread;     // it showed: read as it hides
            public bool Written;    // the save's side was put right while the replay went on
        }

        private readonly Zone[] _zones;

        public ZoneLoan(int count) { _zones = new Zone[count]; }

        public int Count { get { return _zones.Length; } }

        /// As the replay begins. `states` and `plants` are copies of the caller's.
        public void Take(int i, bool showing, int seed, byte[] states, object plants)
        {
            Zone z = _zones[i] = new Zone();
            z.Unread = showing;
            if (!showing) Fill(z, seed, states, plants);
        }

        /// The game has yet to write down what this zone is like.
        public bool Unread(int i) { return _zones[i] != null && _zones[i].Unread; }

        /// It has now, before the replay changed anything of it.
        public void Read(int i, int seed, byte[] states, object plants)
        {
            if (Unread(i)) Fill(_zones[i], seed, states, plants);
        }

        private static void Fill(Zone z, int seed, byte[] states, object plants)
        {
            z.Unread = false;
            z.Seed = seed;
            z.States = states;
            z.Plants = plants;
        }

        /// A save is being written: this zone must hold what was kept. The zone itself is put right
        /// after the replay.
        public bool Writes(int i, int seed, byte[] states)
        {
            Zone z = _zones[i];
            if (z == null || z.Unread || Same(z, seed, states)) return false;
            z.Written = true;
            return true;
        }

        /// After the replay: it is not as it was.
        public bool Returns(int i, int seed, byte[] states)
        {
            Zone z = _zones[i];
            if (z == null || z.Unread || !z.Written && Same(z, seed, states)) return false;
            z.Written = false;
            return true;
        }

        /// The game marks every plant that doesn't stand as taken when it saves, one it has yet to put up too:
        /// those from `next` on get back what was written of them `before`. How many were changed.
        public static int Unmark(byte[] states, byte[] before, int next)
        {
            int n = 0;
            if (states == null || before == null || states.Length != before.Length) return 0;
            for (int i = next < 0 ? 0 : next; i < states.Length; i++)
            {
                if (states[i] == before[i]) continue;
                states[i] = before[i];
                n++;
            }
            return n;
        }

        /// A zone made anew with its scene has no number to know it by: which of the `gone` ones it is, by its
        /// name and the place it was authored at. -1 for none.
        public static int Again(string name, Vector3 at, string[] names, Vector3[] places, bool[] gone)
        {
            for (int i = 0; i < names.Length; i++) if (gone[i] && (places[i] - at).sqrMagnitude < 0.01f && names[i] == name) return i;
            return -1;
        }

        /// Things that stood are not taken because their zone went: they get back the mark from `before`. How many.
        public static int Restand(byte[] states, byte[] before, bool[] stood)
        {
            int n = 0;
            if (states == null || before == null || stood == null || states.Length != before.Length || states.Length != stood.Length) return 0;
            for (int i = 0; i < states.Length; i++)
            {
                if (!stood[i] || states[i] != Taken || before[i] == Taken) continue;
                states[i] = before[i];
                n++;
            }
            return n;
        }

        private const byte Taken = 255;

        public int Seed(int i) { return _zones[i].Seed; }
        public byte[] States(int i) { return _zones[i].States != null ? (byte[])_zones[i].States.Clone() : null; }
        public object Plants(int i) { return _zones[i].Plants; }

        private static bool Same(Zone z, int seed, byte[] states)
        {
            if (seed != z.Seed || (states == null) != (z.States == null)) return false;
            if (states == null) return true;
            if (states.Length != z.States.Length) return false;
            for (int i = 0; i < states.Length; i++) if (states[i] != z.States[i]) return false;
            return true;
        }
    }
}
