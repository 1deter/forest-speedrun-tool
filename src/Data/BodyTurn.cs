using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Which way a cannibal's body faced at a capture (T-2278): the game
    // turns the object its Animator sits on, under a root that stays as it
    // was spawned (PC, 2027-01-01), and the record's own yaw is the root's.
    // Kept as degrees from the root, so it also fits a kind whose root does
    // turn. A sleeper's stands in its pose (Data/SleepPose).
    //
    // In memory `/b<degrees>` at the very end of the cannibal's entry
    // (EnemyRecord). In a savestate file a line of its own, `turns`, by the
    // entry's number in `enemies`, as `sleepers`: a version before it
    // refuses an entry with more in it.
    // ------------------------------------------------------------------
    public static class BodyTurn
    {
        private const string Mark = "/b";

        /// From -180 to 180.
        public static float Of(float body, float root)
        {
            float d = (body - root) % 360f;
            if (float.IsNaN(d)) return 0f;
            if (d > 180f) d -= 360f;
            if (d < -180f) d += 360f;
            return d;
        }

        public static string Encode(float turn) { return Mark + turn.ToString("0.#", CultureInfo.InvariantCulture); }

        /// Takes the turn off an entry's end; the entry as it was when it holds none.
        public static string Cut(string entry, out float? turn)
        {
            turn = null;
            if (entry == null) return null;
            int at = entry.LastIndexOf('/');
            // Behind the place only: the kind may hold anything.
            int place = entry.IndexOf('@');
            if (place < 0 || at < place || at + 1 >= entry.Length || entry[at + 1] != 'b') return entry;
            float t;
            if (VectorText.TryParseFloat(entry.Substring(at + 2), out t)) turn = t;
            return entry.Substring(0, at);
        }

        /// The entries without their turns, and the `turns` line ("" when nobody has one).
        public static string[] Apart(IList<string> entries, out string turns)
        {
            string[] plain = new string[entries.Count];
            StringBuilder s = new StringBuilder();
            for (int i = 0; i < entries.Count; i++)
            {
                float? turn;
                plain[i] = Cut(entries[i], out turn);
                if (turn == null) continue;
                if (s.Length > 0) s.Append(';');
                s.Append(i.ToString(CultureInfo.InvariantCulture)).Append('=').Append(turn.Value.ToString("0.#", CultureInfo.InvariantCulture));
            }
            turns = s.ToString();
            return plain;
        }

        /// The other way round; what does not read is left out.
        public static void Together(IList<string> entries, string turns)
        {
            if (entries == null || string.IsNullOrEmpty(turns)) return;
            string[] all = turns.Split(';');
            for (int i = 0; i < all.Length; i++)
            {
                int eq = all[i].IndexOf('=');
                int n;
                float t;
                if (eq <= 0 || !int.TryParse(all[i].Substring(0, eq), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ||
                    !VectorText.TryParseFloat(all[i].Substring(eq + 1), out t)) continue;
                float? had;
                if (n < 0 || n >= entries.Count) continue;
                Cut(entries[n], out had);
                if (had == null) entries[n] += Encode(t);
            }
        }
    }
}
